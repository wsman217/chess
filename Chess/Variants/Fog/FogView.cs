namespace Chess.Variants;

using Engine;

/// <summary>
/// Board view for fog of war. A square is visible exactly when it holds a
/// piece of the viewer's colour or is attacked by one: sliders reveal the
/// squares along their line up to and including the first blocker, while
/// knights, kings and pawns reveal their own square plus what they attack.
/// Invisible squares are masked outright, castling rights are dropped because
/// they would name unseen squares, en passant is hidden while the pawn that
/// just moved stays invisible, and history carries the viewer's own moves only.
/// </summary>
public sealed class FogView : IBoardView
{
    public static FogView Instance { get; } = new();

    private const string NoCastlingRights = "-";

    public bool RevealsToSpectators => false;

    public bool IsVisible(GameState state, Color viewer, int square)
    {
        return Visibility.CanSee(state, viewer, square);
    }

    public string RenderFen(GameState state, Color? viewer)
    {
        var enPassant = EnPassant(state, viewer) < 0 ? "-" : null;
        return viewer is not { } seat
            ? Fen.Generate(state, _ => Fen.HiddenSquare, NoCastlingRights, enPassant)
            : Fen.Generate(state, square => Symbol(state, seat, square), NoCastlingRights, enPassant);
    }

    public int EnPassant(GameState state, Color? viewer)
    {
        var target = state.EnPassantSquare;
        if (target < 0 || viewer is not { } seat)
            return -1;
        var pusher = state.SideToMove == Color.White ? target - 8 : target + 8;
        return Visibility.CanSee(state, seat, pusher) ? target : -1;
    }

    public IReadOnlyList<HistoryEntry> History(IReadOnlyList<HistoryEntry> history, Color? viewer)
    {
        if (viewer is not { } seat)
            return new List<HistoryEntry>();

        var own = new List<HistoryEntry>(history.Count);
        for (var i = 0; i < history.Count; i++)
        {
            // Moves alternate from the initial position, so the index parity
            // identifies the side that played each move. Entries keep their
            // original move number, so the viewer's list still reads 1., 2., 3.
            if ((i % 2 == 0) == (seat == Color.White))
                own.Add(history[i]);
        }

        return own;
    }

    public bool RevealsResult(Color? viewer)
    {
        return true;
    }

    private static char Symbol(GameState state, Color viewer, int square)
    {
        if (!Visibility.CanSee(state, viewer, square))
            return Fen.HiddenSquare;
        var piece = state.Board[square];
        return piece.IsEmpty ? '\0' : Fen.SymbolOf(piece);
    }
}