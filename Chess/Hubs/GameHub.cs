namespace Chess.Hubs;

using Engine;
using Models;
using Services;
using Variants;
using Microsoft.AspNetCore.SignalR;

public sealed class GameHub : Hub<IGameClient>
{
    private readonly GameStore _store;

    public GameHub(GameStore store)
    {
        _store = store;
    }

    public int ReconnectGraceMs { get; set; } = 30000;

    public async Task<GameDto?> JoinGame(string gameId)
    {
        var game = _store.Find(gameId);
        if (game == null)
        {
            await Clients.Caller.Error("Game not found.");
            return null;
        }

        GameDto? callerDto = null;
        GameDto? opponentDto = null;
        string? opponentConnection = null;
        var started = false;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            if (seat == null &&
                (game.Status == GameStatus.Waiting ||
                 game.Status == GameStatus.Setup ||
                 game.Status == GameStatus.Active))
            {
                if (game.WhiteConnection == null)
                {
                    game.WhiteConnection = Context.ConnectionId;
                    seat = Color.White;
                }
                else if (game.BlackConnection == null)
                {
                    game.BlackConnection = Context.ConnectionId;
                    seat = Color.Black;
                }
            }

            if (seat != null)
            {
                if (game.Status == GameStatus.Waiting &&
                    game.WhiteConnection != null &&
                    game.BlackConnection != null)
                {
                    game.Status = game.Variant.RequiresSetup
                        ? GameStatus.Setup
                        : GameStatus.Active;
                    started = true;
                }

                opponentConnection = seat == Color.White ? game.BlackConnection : game.WhiteConnection;
                callerDto = GameSnapshot.Build(game, Context.ConnectionId);
                if (opponentConnection != null)
                    opponentDto = GameSnapshot.Build(game, opponentConnection);
            }
        }

        if (callerDto == null)
        {
            await Clients.Caller.Error("Unable to join this game.");
            return null;
        }

        _store.Associate(Context.ConnectionId, game.Id);

        if (opponentConnection != null && opponentDto != null)
        {
            await Clients.Client(opponentConnection).GameUpdated(opponentDto);
            if (started)
                await Clients.Client(opponentConnection).OpponentJoined(opponentDto);
        }

        await Clients.Caller.GameUpdated(callerDto);
        return callerDto;
    }

    public async Task MakeMove(int from, int to, string? promotion)
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        var promotionDef = GameSnapshot.ParsePiece(promotion, game.Variant.Pieces);
        if (promotion != null && promotionDef is null)
        {
            await Clients.Caller.Error("Unknown promotion piece.");
            return;
        }

        await ApplyAction(new Move(from, to, MoveFlags.None, promotionDef));
    }

    public async Task PlacePiece(int square, string piece)
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        var def = GameSnapshot.ParsePiece(piece, game.Variant.Pieces);
        if (def is null)
        {
            await Clients.Caller.Error("Invalid placement piece.");
            return;
        }

        await ApplyAction(new Move(-1, square, MoveFlags.Placement, def));
    }

    public async Task RemovePiece(int square)
    {
        await ApplyAction(new Move(square, -1, MoveFlags.Placement));
    }

    public async Task FinishSetup()
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        GameDto? whiteDto = null;
        GameDto? blackDto = null;
        string? whiteConnection;
        string? blackConnection;
        var rejectReason = (string?)null;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;

            var reason = game.Status != GameStatus.Setup || seat == null
                ? "Setup cannot be finished now."
                : NotReadyReason(game, seat.Value);
            if (reason != null)
            {
                rejectReason = reason;
            }
            else
            {
                if (seat == Color.White)
                    game.WhiteSetupDone = true;
                else
                    game.BlackSetupDone = true;

                if (game.WhiteSetupDone && game.BlackSetupDone)
                {
                    if (game.Engine.State.Ext is PlacementState placement)
                        placement.SetupComplete = true;
                    game.Status = GameStatus.Active;
                }

                if (whiteConnection != null)
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                if (blackConnection != null)
                    blackDto = GameSnapshot.Build(game, blackConnection);
            }
        }

        if (rejectReason != null)
        {
            await Clients.Caller.Error(rejectReason);
            return;
        }

        if (whiteConnection != null && whiteDto != null)
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        if (blackConnection != null && blackDto != null)
            await Clients.Client(blackConnection).GameUpdated(blackDto);
    }

    public async Task OfferDraw()
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        string? target;
        Color offerer;
        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            if (game.Status != GameStatus.Active || seat == null || game.DrawOfferedBy != null)
            {
                target = null;
                offerer = Color.White;
            }
            else
            {
                offerer = seat.Value;
                game.DrawOfferedBy = offerer;
                target = offerer == Color.White ? game.BlackConnection : game.WhiteConnection;
            }
        }

        if (target == null)
        {
            await Clients.Caller.Error("Draw offer unavailable.");
            return;
        }

        await Clients.Client(target).DrawOffered(GameSnapshot.ColorName(offerer));
    }

    public async Task RespondDraw(bool accept)
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        GameDto? whiteDto = null;
        GameDto? blackDto = null;
        ResultDto? ended = null;
        string? whiteConnection;
        string? blackConnection;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            if (game.Status != GameStatus.Active ||
                game.DrawOfferedBy == null ||
                seat == null ||
                seat == game.DrawOfferedBy)
            {
                whiteConnection = null;
                blackConnection = null;
            }
            else if (accept)
            {
                game.DrawOfferedBy = null;
                game.Status = GameStatus.Ended;
                game.Result = GameResult.Draw(GameResultReason.DrawAgreement);
                whiteConnection = game.WhiteConnection;
                blackConnection = game.BlackConnection;
                ended = new ResultDto(null, nameof(GameResultReason.DrawAgreement));
                if (whiteConnection != null)
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                if (blackConnection != null)
                    blackDto = GameSnapshot.Build(game, blackConnection);
            }
            else
            {
                game.DrawOfferedBy = null;
                whiteConnection = game.WhiteConnection;
                blackConnection = game.BlackConnection;
                if (whiteConnection != null)
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                if (blackConnection != null)
                    blackDto = GameSnapshot.Build(game, blackConnection);
            }
        }

        if (whiteConnection != null && whiteDto != null)
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        if (blackConnection != null && blackDto != null)
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        if (ended != null)
            await SendGameEnded(game, ended);
    }

    public async Task Resign()
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        GameDto? whiteDto = null;
        GameDto? blackDto = null;
        ResultDto? ended = null;
        string? whiteConnection;
        string? blackConnection;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;
            if (game.Status is GameStatus.Active or GameStatus.Setup && seat != null)
            {
                game.Status = GameStatus.Ended;
                game.Result = GameResult.Win(seat.Value.Opposite(), GameResultReason.Resignation);
                ended = new ResultDto(
                    GameSnapshot.ColorName(seat.Value.Opposite()),
                    nameof(GameResultReason.Resignation));
                if (whiteConnection != null)
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                if (blackConnection != null)
                    blackDto = GameSnapshot.Build(game, blackConnection);
            }
        }

        if (whiteConnection != null && whiteDto != null)
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        if (blackConnection != null && blackDto != null)
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        if (ended != null)
            await SendGameEnded(game, ended);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var games = _store.GamesWithSeat(Context.ConnectionId);
        _store.Disassociate(Context.ConnectionId);

        foreach (var game in games)
        {
            Color? seatColor;
            lock (game.Sync)
            {
                seatColor = game.SeatOf(Context.ConnectionId);
                if (seatColor == Color.White)
                    game.WhiteConnection = null;
                else if (seatColor == Color.Black)
                    game.BlackConnection = null;
                else
                    seatColor = null;
            }

            if (seatColor == null ||
                game.Status is not (GameStatus.Active or GameStatus.Setup))
                continue;

            if (ReconnectGraceMs > 0)
                await Task.Delay(ReconnectGraceMs);

            GameDto? otherDto = null;
            ResultDto? ended = null;
            string? otherConnection;
            bool seatStillEmpty;
            lock (game.Sync)
            {
                seatStillEmpty = seatColor == Color.White
                    ? game.WhiteConnection == null
                    : game.BlackConnection == null;
                otherConnection = seatColor == Color.White ? game.BlackConnection : game.WhiteConnection;
                if (game.Status is GameStatus.Active or GameStatus.Setup && seatStillEmpty)
                {
                    game.Status = GameStatus.Ended;
                    game.Result = GameResult.Win(seatColor.Value.Opposite(), GameResultReason.OpponentLeft);
                    ended = new ResultDto(
                        GameSnapshot.ColorName(seatColor.Value.Opposite()),
                        nameof(GameResultReason.OpponentLeft));
                    if (otherConnection != null)
                        otherDto = GameSnapshot.Build(game, otherConnection);
                }
            }

            if (otherConnection != null && otherDto != null)
            {
                if (ended != null)
                    await Clients.Client(otherConnection).OpponentLeft();
                await Clients.Client(otherConnection).GameUpdated(otherDto);
            }

            if (ended != null)
                await SendGameEnded(game, ended);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task ApplyAction(Move move)
    {
        var game = RequireGame(out var error);
        if (game == null)
        {
            await Clients.Caller.Error(error!);
            return;
        }

        GameDto? whiteDto = null;
        GameDto? blackDto = null;
        ResultDto? ended = null;
        string? whiteConnection;
        string? blackConnection;
        var rejected = false;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;
            var mover = game.Engine.State.SideToMove;
            var moveNumber = game.Engine.State.FullmoveNumber;

            if (game.Status == GameStatus.Setup)
            {
                if (seat == null || !TryApplySetupMove(game, seat.Value, move))
                {
                    rejected = true;
                }
                else
                {
                    if (whiteConnection != null)
                        whiteDto = GameSnapshot.Build(game, whiteConnection);
                    if (blackConnection != null)
                        blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
            else if (game.Status != GameStatus.Active ||
                     seat == null ||
                     game.Engine.State.SideToMove != seat ||
                     !game.Engine.TryMakeMove(move, out var applied, out var san))
            {
                rejected = true;
            }
            else
            {
                game.DrawOfferedBy = null;
                game.History.Add(new HistoryEntry(applied, san, mover, moveNumber));
                var result = game.Engine.GetResult();
                if (result != null)
                {
                    game.Status = GameStatus.Ended;
                    game.Result = result;
                    ended = new ResultDto(
                        result.Winner is Color winner ? GameSnapshot.ColorName(winner) : null,
                        result.Reason.ToString());
                }

                if (whiteConnection != null)
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                if (blackConnection != null)
                    blackDto = GameSnapshot.Build(game, blackConnection);
            }
        }

        if (rejected)
        {
            await Clients.Caller.Error("Move is not allowed.");
            return;
        }

        if (whiteConnection != null && whiteDto != null)
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        if (blackConnection != null && blackDto != null)
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        if (ended != null)
            await SendGameEnded(game, ended);
    }

    // A tray variant is ready when nothing left in the tray would block play:
    // the variant may demand the whole army, but the king is required either
    // way — a seat with its royal still in the tray cannot make a first move.
    private static string? NotReadyReason(Game game, Color seat)
    {
        var tray = PlacementSetupMoves.TrayOf(game.Engine.State, seat);
        if (tray == null)
            return null;
        if (game.Variant.RequiresFullPlacement && tray.Count > 0)
            return "Place all your pieces before finishing setup.";
        if (tray.Any(def => def is IRoyal))
            return "Place your king before finishing setup.";
        return null;
    }

    private static bool TryApplySetupMove(Game game, Color seat, Move move)
    {
        var state = game.Engine.State;
        if (move.IsPlacement)
        {
            return move.From < 0
                ? move.Promotion is { } def && PlacementSetupMoves.TryPlace(state, seat, move.To, def)
                : PlacementSetupMoves.TryReturn(state, seat, move.From);
        }

        foreach (var candidate in PlacementSetupMoves.Generate(state, seat))
        {
            if (!candidate.SameAction(move))
                continue;
            var piece = state.Board[move.From];
            state.RecordSet(move.From, Piece.Empty);
            state.RecordSet(move.To, piece);
            return true;
        }

        return false;
    }

    private Game? RequireGame(out string? error)
    {
        var game = _store.ForConnection(Context.ConnectionId);
        error = game == null ? "Not joined to a game." : null;
        return game;
    }

    private async Task SendGameEnded(Game game, ResultDto result)
    {
        string? whiteConnection;
        string? blackConnection;
        lock (game.Sync)
        {
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;
        }

        if (whiteConnection != null)
            await Clients.Client(whiteConnection).GameEnded(result);
        if (blackConnection != null)
            await Clients.Client(blackConnection).GameEnded(result);
    }
}