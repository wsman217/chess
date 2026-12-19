namespace Chess.Hubs;

using Engine;
using Models;
using Services;
using Microsoft.AspNetCore.SignalR;

public sealed class GameHub(GameStore store) : Hub<IGameClient>
{
    public int ReconnectGraceMs { get; init; } = 30000;

    public async Task<GameDto?> JoinGame(string gameId)
    {
        var game = store.Find(gameId);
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
            if (seat == null && game.Status is GameStatus.Waiting or GameStatus.Setup or GameStatus.Active)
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
                if (game is { Status: GameStatus.Waiting, WhiteConnection: not null, BlackConnection: not null })
                {
                    game.Status = game.Variant.RequiresSetup ? GameStatus.Setup : GameStatus.Active;
                    started = true;
                }

                opponentConnection = seat.IsWhite() ? game.BlackConnection : game.WhiteConnection;
                callerDto = GameSnapshot.Build(game, Context.ConnectionId);
                if (opponentConnection != null)
                {
                    opponentDto = GameSnapshot.Build(game, opponentConnection);
                }
            }
        }

        if (callerDto == null)
        {
            await Clients.Caller.Error("Unable to join this game.");
            return null;
        }

        store.Associate(Context.ConnectionId, game.Id);

        if (opponentConnection != null && opponentDto != null)
        {
            await Clients.Client(opponentConnection).GameUpdated(opponentDto);
            if (started)
            {
                await Clients.Client(opponentConnection).OpponentJoined(opponentDto);
            }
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

        var promotionDef = game.Variant.Pieces.ParsePiece(promotion);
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

        var def = game.Variant.Pieces.ParsePiece(piece);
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
        string? rejectReason = null;

        lock (game.Sync)
        {
            var seat = game.SeatOf(Context.ConnectionId);
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;

            var reason = game.Status != GameStatus.Setup || seat == null
                ? "Setup cannot be finished now."
                : game.Variant.SetupRules.NotReadyReason(game.Engine.State, seat.Value);
            if (reason != null)
            {
                rejectReason = reason;
            }
            else
            {
                if (seat.IsWhite())
                {
                    game.WhiteSetupDone = true;
                }
                else
                {
                    game.BlackSetupDone = true;
                }

                if (game is { WhiteSetupDone: true, BlackSetupDone: true })
                {
                    game.Variant.SetupRules.OnSetupComplete(game.Engine.State);
                    game.Status = GameStatus.Active;
                }

                if (whiteConnection != null)
                {
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                }
                if (blackConnection != null)
                {
                    blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
        }

        if (rejectReason != null)
        {
            await Clients.Caller.Error(rejectReason);
            return;
        }

        if (whiteConnection != null && whiteDto != null)
        {
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        }
        if (blackConnection != null && blackDto != null)
        {
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        }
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
                target = offerer.IsWhite() ? game.BlackConnection : game.WhiteConnection;
            }
        }

        if (target == null)
        {
            await Clients.Caller.Error("Draw offer unavailable.");
            return;
        }

        await Clients.Client(target).DrawOffered(offerer.ColorName());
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
            if (game.Status != GameStatus.Active 
                || game.DrawOfferedBy == null 
                || seat == null 
                || seat == game.DrawOfferedBy)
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
                {
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                }
                if (blackConnection != null)
                {
                    blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
            else
            {
                game.DrawOfferedBy = null;
                whiteConnection = game.WhiteConnection;
                blackConnection = game.BlackConnection;
                if (whiteConnection != null)
                {
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                }
                if (blackConnection != null)
                {
                    blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
        }

        if (whiteConnection != null && whiteDto != null)
        {
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        }
        if (blackConnection != null && blackDto != null)
        {
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        }
        if (ended != null)
        {
            await SendGameEnded(game, ended);
        }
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
                    seat.Value.Opposite().ColorName(),
                    nameof(GameResultReason.Resignation));
                if (whiteConnection != null)
                {
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                }
                if (blackConnection != null)
                {
                    blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
        }

        if (whiteConnection != null && whiteDto != null)
        {
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        }
        if (blackConnection != null && blackDto != null)
        {
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        }
        if (ended != null)
        {
            await SendGameEnded(game, ended);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var games = store.GamesWithSeat(Context.ConnectionId);
        store.Disassociate(Context.ConnectionId);

        foreach (var game in games)
        {
            Color? seatColor;
            lock (game.Sync)
            {
                seatColor = game.SeatOf(Context.ConnectionId);
                if (seatColor.IsWhite())
                {
                    game.WhiteConnection = null;
                }
                else if (seatColor == Color.Black)
                {
                    game.BlackConnection = null;
                }
                else
                {
                    seatColor = null;
                }
            }

            if (seatColor == null || game.Status is not (GameStatus.Active or GameStatus.Setup))
            {
                continue;
            }

            if (ReconnectGraceMs > 0)
            {
                await Task.Delay(ReconnectGraceMs);
            }

            GameDto? otherDto = null;
            ResultDto? ended = null;
            string? otherConnection;
            lock (game.Sync)
            {
                var seatStillEmpty = seatColor.IsWhite()
                    ? game.WhiteConnection == null
                    : game.BlackConnection == null;
                otherConnection = seatColor.IsWhite() ? game.BlackConnection : game.WhiteConnection;
                if (game.Status is GameStatus.Active or GameStatus.Setup && seatStillEmpty)
                {
                    game.Status = GameStatus.Ended;
                    game.Result = GameResult.Win(seatColor.Value.Opposite(), GameResultReason.OpponentLeft);
                    ended = new ResultDto(
                        seatColor.Value.Opposite().ColorName(),
                        nameof(GameResultReason.OpponentLeft));
                    if (otherConnection != null)
                    {
                        otherDto = GameSnapshot.Build(game, otherConnection);
                    }
                }
            }

            if (otherConnection != null && otherDto != null)
            {
                if (ended != null)
                {
                    await Clients.Client(otherConnection).OpponentLeft();
                }
                await Clients.Client(otherConnection).GameUpdated(otherDto);
            }

            if (ended != null)
            {
                await SendGameEnded(game, ended);
            }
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
            var moveNumber = game.Engine.State.FullMoveNumber;

            if (game.Status == GameStatus.Setup)
            {
                if (seat == null || !game.Variant.SetupRules.TryApply(game.Engine.State, seat.Value, move))
                {
                    rejected = true;
                }
                else
                {
                    if (whiteConnection != null)
                    {
                        whiteDto = GameSnapshot.Build(game, whiteConnection);
                    }
                    if (blackConnection != null)
                    {
                        blackDto = GameSnapshot.Build(game, blackConnection);
                    }
                }
            }
            else if (game.Status != GameStatus.Active 
                     || seat == null 
                     || game.Engine.State.SideToMove != seat 
                     || !game.Engine.TryMakeMove(move, out var applied, out var san))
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
                        result.Winner is { } winner ? winner.ColorName() : null,
                        result.Reason.ToString());
                }

                if (whiteConnection != null)
                {
                    whiteDto = GameSnapshot.Build(game, whiteConnection);
                }
                if (blackConnection != null)
                {
                    blackDto = GameSnapshot.Build(game, blackConnection);
                }
            }
        }

        if (rejected)
        {
            await Clients.Caller.Error("Move is not allowed.");
            return;
        }

        if (whiteConnection != null && whiteDto != null)
        {
            await Clients.Client(whiteConnection).GameUpdated(whiteDto);
        }
        if (blackConnection != null && blackDto != null)
        {
            await Clients.Client(blackConnection).GameUpdated(blackDto);
        }
        if (ended != null)
        {
            await SendGameEnded(game, ended);
        }
    }

    private GameStoreDto? RequireGame(out string? error)
    {
        var game = store.ForConnection(Context.ConnectionId);
        error = game == null ? "Not joined to a game." : null;
        return game;
    }

    private async Task SendGameEnded(GameStoreDto game, ResultDto result)
    {
        string? whiteConnection;
        string? blackConnection;
        lock (game.Sync)
        {
            whiteConnection = game.WhiteConnection;
            blackConnection = game.BlackConnection;
        }

        if (whiteConnection != null)
        {
            await Clients.Client(whiteConnection).GameEnded(result);
        }
        if (blackConnection != null)
        {
            await Clients.Client(blackConnection).GameEnded(result);
        }
    }
}