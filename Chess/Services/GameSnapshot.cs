namespace Chess.Services;

using Engine;
using Models;
using Variants;

public static class GameSnapshot
{
    public static GameDto Build(Game game, string? connectionId)
    {
        var engine = game.Engine;
        var state = engine.State;

        Color? viewerSeat = null;
        string? you = null;
        if (connectionId != null && game.SeatOf(connectionId) is { } seat)
        {
            viewerSeat = seat;
            you = ColorName(seat);
        }

        var setupPhase = game.Status == GameStatus.Setup;
        var view = game.Variant.BoardView;

        var fen = setupPhase
            ? HiddenSetupFen(game, viewerSeat)
            : view.RenderFen(state, viewerSeat);

        var enPassant = view.EnPassant(state, viewerSeat);

        IReadOnlyList<Move> legal;
        if (setupPhase)
            legal = viewerSeat is { } mine
                ? PlacementSetupMoves.Generate(state, mine)
                : [];
        else if (game.Status == GameStatus.Ended ||
                 !MaySeeMoves(view, viewerSeat, state.SideToMove))
            legal = new List<Move>();
        else
            legal = engine.GetLegalMoves();

        // An en passant capture is only offered when the viewer can see the
        // pawn that just moved, since the move itself would reveal it.
        if (state.EnPassantSquare >= 0 && enPassant < 0)
            legal = legal.Where(move => (move.Flags & MoveFlags.EnPassant) == 0).ToList();

        var shownHistory = view.History(game.History, viewerSeat);
        var history = new List<HistoryMoveDto>(shownHistory.Count);
        foreach (var entry in shownHistory)
            history.Add(ToDto(entry));

        var showResult = game.Result == null || view.RevealsResult(viewerSeat);

        var legalMoves = new List<MoveDto>(legal.Count);
        foreach (var move in legal)
            legalMoves.Add(ToDto(move));

        var checkSquare = !setupPhase &&
                          engine.Variant.Legality.IsInCheck(state, state.SideToMove)
            ? state.Board.KingSquare(state.SideToMove)
            : -1;

        var placement = state.Ext as PlacementState;
        var setupActive = placement != null && !placement.SetupComplete;
        var checks = state.Ext as ThreeCheckState;
        var setupDone = !setupActive ||
                        (viewerSeat is { } self && SeatSetupDone(game, self));
        var opponentDone = !setupActive ||
                           (viewerSeat is { } viewer && SeatSetupDone(game, viewer.Opposite()));
        var tray = setupPhase && viewerSeat is { } trayHolder
            ? TraySymbols(state, trayHolder)
            : null;

        // A check marker would otherwise point straight at a king the viewer
        // is not allowed to see.
        var showCheck = Squares.IsValid(checkSquare) &&
                        (view.RevealsToSpectators ||
                         (viewerSeat is { } watcher && view.IsVisible(state, watcher, checkSquare)));

        return new GameDto
        {
            Id = game.Id,
            Variant = game.Variant.Id,
            VariantName = game.Variant.Name,
            Fen = fen,
            Turn = ColorName(state.SideToMove),
            Status = StatusName(game.Status),
            EnPassant = enPassant,
            You = you,
            WhitePresent = game.WhiteConnection != null,
            BlackPresent = game.BlackConnection != null,
            LegalMoves = legalMoves,
            History = history,
            DrawOfferedBy = game.DrawOfferedBy is { } offerer ? ColorName(offerer) : null,
            Result = showResult && game.Result is { } result
                ? new ResultDto(result.Winner is { } winner ? ColorName(winner) : null, result.Reason.ToString())
                : null,
            CheckSquare = showCheck ? checkSquare : null,
            SetupDone = setupDone,
            OpponentSetupDone = opponentDone,
            Tray = tray,
            WhiteChecks = checks?.WhiteChecks ?? 0,
            BlackChecks = checks?.BlackChecks ?? 0
        };
    }

    public static MoveDto ToDto(Move move)
    {
        return new MoveDto(move.From, move.To, PromotionName(move.Promotion), (int)move.Flags);
    }

    public static HistoryMoveDto ToDto(HistoryEntry entry)
    {
        return new HistoryMoveDto(
            entry.Move.From,
            entry.Move.To,
            PromotionName(entry.Move.Promotion),
            (int)entry.Move.Flags,
            entry.San,
            entry.Number,
            ColorName(entry.Side));
    }

    public static string ColorName(Color color)
    {
        return color == Color.White ? "white" : "black";
    }

    public static string? PromotionName(PieceDefinition? def)
    {
        return def?.FenSymbol.ToString();
    }

    public static PieceDefinition? ParsePiece(string? symbol, PieceCatalog pieces)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return null;
        symbol = symbol.Trim();
        return symbol.Length == 1 ? pieces.FindBySymbol(symbol[0]) : null;
    }

    // During the setup phase each player sees their own half exactly as they arranged it,
    // while the opponent's half is faked with the variant's untouched setup position so
    // nothing about the hidden placement leaks; spectators see the faked position for both
    // halves. Once setup finishes the real position is served to everyone.
    private static string HiddenSetupFen(Game game, Color? viewer)
    {
        var actual = game.Engine.State;
        var standard = new GameState(game.Variant.Pieces);
        game.Variant.Setup.Apply(standard, Random.Shared);
        if (viewer is { } mine)
            for (var square = 0; square < Squares.Count; square++)
                if (PlacementSetupMoves.InOwnHalf(mine, square))
                    standard.Board.SetPiece(square, actual.Board[square]);

        return Fen.Generate(standard);
    }

    private static List<string>? TraySymbols(GameState state, Color seat)
    {
        var tray = PlacementSetupMoves.TrayOf(state, seat);
        if (tray == null)
            return null;
        var symbols = new List<string>(tray.Count);
        foreach (var def in tray)
            symbols.Add(def.FenSymbol.ToString());
        return symbols;
    }

    private static bool SeatSetupDone(Game game, Color seat)
    {
        return seat == Color.White ? game.WhiteSetupDone : game.BlackSetupDone;
    }

    // Open variants publish the move list to everyone. Hidden-information
    // variants only show it to the player whose turn it is, because the list
    // itself would otherwise reveal where the opponent's pieces stand.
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