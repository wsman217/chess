using Chess.Variants.ThreeCheck;

namespace Chess.Services;

using Engine;
using Models;
using Variants;

public static class GameSnapshot
{
    public static GameDto Build(GameStoreDto game, string? connectionId)
    {
        var engine = game.Engine;
        var state = engine.State;

        Color? viewerSeat = null;
        string? you = null;
        if (connectionId != null && game.SeatOf(connectionId) is { } seat)
        {
            viewerSeat = seat;
            you = seat.ColorName();
        }

        var setupPhase = game.Status == GameStatus.Setup;
        var view = game.Variant.BoardView;

        var fen = setupPhase
            ? Fen.GenerateHiddenSetupFen(game, viewerSeat)
            : view.RenderFen(state, viewerSeat);

        var enPassant = view.EnPassant(state, viewerSeat);

        IReadOnlyList<Move> legal;
        if (setupPhase)
        {
            legal = viewerSeat is { } mine
                ? game.Variant.SetupRules.Generate(state, mine)
                : [];
        }
        else if (game.Status == GameStatus.Ended || !MaySeeMoves(view, viewerSeat, state.SideToMove))
        {
            legal = new List<Move>();
        }
        else
        {
            legal = engine.GetLegalMoves();
        }

        if (state.EnPassantSquare >= 0 && enPassant < 0)
        {
            legal = [.. legal.Where(move => move.Flags.HasFlag(MoveFlags.EnPassant))];
        }

        var shownHistory = view.History(game.History, viewerSeat);
        var history = new List<HistoryMoveDto>(shownHistory.Count);
        history.AddRange(shownHistory.Select(entry => entry.ToDto()));

        var showResult = game.Result == null || view.RevealsResult(viewerSeat);

        var legalMoves = new List<MoveDto>(legal.Count);
        legalMoves.AddRange(legal.Select(move => move.ToDto()));

        var checkSquare = !setupPhase && engine.Variant.Legality.IsInCheck(state, state.SideToMove)
            ? state.Board.KingSquare(state.SideToMove)
            : -1;

        var checks = state.ExtraState as ThreeCheckState;
        var setupDone = !setupPhase || (viewerSeat is { } self && SeatSetupDone(game, self));
        var opponentDone = !setupPhase || (viewerSeat is { } viewer && SeatSetupDone(game, viewer.Opposite()));
        var tray = setupPhase && viewerSeat is { } trayHolder
            ? TraySymbols(game.Variant.SetupRules, state, trayHolder)
            : null;

        // A check marker would otherwise point straight at a king the viewer
        // is not allowed to see.
        var showCheck = Squares.IsValid(checkSquare) 
                        && (view.RevealsToSpectators || (viewerSeat is { } watcher 
                                                         && view.IsVisible(state, watcher, checkSquare)));

        return new GameDto
        {
            Id = game.Id,
            Variant = game.Variant.Id,
            VariantName = game.Variant.Name,
            Fen = fen,
            Turn = state.SideToMove.ColorName(),
            Status = StatusName(game.Status),
            EnPassant = enPassant,
            You = you,
            WhitePresent = game.WhiteConnection != null,
            BlackPresent = game.BlackConnection != null,
            LegalMoves = legalMoves,
            History = history,
            DrawOfferedBy = game.DrawOfferedBy is { } offerer ? offerer.ColorName() : null,
            Result = showResult && game.Result is { } result
                ? new ResultDto(result.Winner is { } winner ? winner.ColorName() : null, result.Reason.ToString())
                : null,
            CheckSquare = showCheck ? checkSquare : null,
            SetupDone = setupDone,
            OpponentSetupDone = opponentDone,
            Tray = tray,
            WhiteChecks = checks?.WhiteChecks ?? 0,
            BlackChecks = checks?.BlackChecks ?? 0
        };
    }
    
    private static List<string>? TraySymbols(ISetupRules rules, GameState state, Color seat)
    {
        var tray = rules.Tray(state, seat);
        if (tray == null)
        {
            return null;
        }
        var symbols = new List<string>(tray.Count);
        symbols.AddRange(tray.Select(def => def.FenSymbol.ToString()));
        return symbols;
    }

    private static bool SeatSetupDone(GameStoreDto game, Color seat)
    {
        return seat.IsWhite() ? game.WhiteSetupDone : game.BlackSetupDone;
    }

    private static bool MaySeeMoves(IBoardView view, Color? viewer, Color sideToMove)
    {
        return view.RevealsToSpectators || (viewer is { } seat && seat == sideToMove);
    }

    private static string StatusName(GameStatus status)
    {
        return status switch
        {
            GameStatus.Waiting => "waiting",
            GameStatus.Setup => "setup",
            GameStatus.Active => "active",
            _ => "ended"
        };
    }
}