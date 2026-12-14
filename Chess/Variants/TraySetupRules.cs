namespace Chess.Variants;

using Engine;

/// <summary>
/// Arrangement from a tray: each seat's army waits in its tray and may only be
/// set down on empty squares of its own half, so nothing can be duplicated or
/// taken from the opponent. Finishing setup can demand the whole army stand on
/// the board or merely the king — either way the seat arranges in secret, with
/// the opponent's half served as the variant's untouched setup position.
/// Shared by every variant that arranges this way; variants with a different
/// arrangement implement <see cref="ISetupRules"/> themselves.
/// </summary>
public sealed class TraySetupRules : ISetupRules
{
    private readonly bool _requiresFullPlacement;

    public TraySetupRules(bool requiresFullPlacement)
    {
        _requiresFullPlacement = requiresFullPlacement;
    }

    /// <summary>Every own piece standing on its own half may move to any empty square of that half.</summary>
    public IReadOnlyList<Move> Generate(GameState state, Color seat)
    {
        var moves = new List<Move>();
        for (var from = 0; from < Squares.Count; from++)
        {
            if (!InOwnHalf(seat, from))
                continue;
            var piece = state.Board[from];
            if (piece.IsEmpty || piece.Color != seat)
                continue;
            for (var to = 0; to < Squares.Count; to++)
            {
                if (to == from || !InOwnHalf(seat, to) || !state.Board[to].IsEmpty)
                    continue;
                moves.Add(new Move(from, to));
            }
        }

        return moves;
    }

    /// <summary>
    /// Applies one setup action: placement moves deal the named piece out of
    /// the tray or pick a placed one back up, while ordinary moves re-arrange a
    /// standing piece exactly as <see cref="Generate"/> offered it.
    /// </summary>
    public bool TryApply(GameState state, Color seat, Move move)
    {
        if (move.IsPlacement)
        {
            return move.From < 0
                ? move.Promotion is { } def && TryPlace(state, seat, move.To, def)
                : TryReturn(state, seat, move.From);
        }

        foreach (var candidate in Generate(state, seat))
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

    /// <summary>
    /// The seat is ready when nothing left in the tray would block play: the
    /// variant may demand the whole army, but the king is required either way —
    /// a seat with its royal still in the tray cannot make a first move.
    /// </summary>
    public string? NotReadyReason(GameState state, Color seat)
    {
        var tray = Tray(state, seat);
        if (tray == null)
            return null;
        if (_requiresFullPlacement && tray.Count > 0)
            return "Place all your pieces before finishing setup.";
        if (tray.Any(def => def is IRoyal))
            return "Place your king before finishing setup.";
        return null;
    }

    /// <summary>The seat's tray, or null when this setup does not deal pieces from one.</summary>
    public IReadOnlyList<PieceDefinition>? Tray(GameState state, Color seat)
    {
        return MutableTray(state, seat);
    }

    /// <summary>Each seat sees its own half as arranged; the opponent's half stays faked.</summary>
    public bool RevealsSquare(Color viewer, int square)
    {
        return InOwnHalf(viewer, square);
    }

    /// <summary>Records completion so the placement phase stops suppressing engine moves.</summary>
    public void OnSetupComplete(GameState state)
    {
        if (state.Ext is PlacementState placement)
            placement.SetupComplete = true;
    }

    // Takes the piece out of the seat's tray and writes it to an empty square of
    // their own half; the tray is the only source, so a seat can never place a
    // piece it does not own or duplicate one already on the board.
    private bool TryPlace(GameState state, Color seat, int square, PieceDefinition def)
    {
        if (!InOwnHalf(seat, square) || !state.Board[square].IsEmpty)
            return false;
        var tray = MutableTray(state, seat);
        if (tray == null)
            return false;
        var index = tray.IndexOf(def);
        if (index < 0)
            return false;
        tray.RemoveAt(index);
        state.RecordSet(square, new Piece(seat, def));
        return true;
    }

    // Picks a placed piece back up: the square is cleared and the definition
    // returns to the seat's tray, ready to be placed somewhere else.
    private bool TryReturn(GameState state, Color seat, int square)
    {
        if (!InOwnHalf(seat, square))
            return false;
        var piece = state.Board[square];
        if (piece.IsEmpty || piece.Color != seat)
            return false;
        var tray = MutableTray(state, seat);
        if (tray == null)
            return false;
        tray.Add(piece.Def!);
        state.RecordSet(square, Piece.Empty);
        return true;
    }

    private static List<PieceDefinition>? MutableTray(GameState state, Color seat)
    {
        return state.Ext is PlacementState { UsesTray: true } placement
            ? placement.TrayOf(seat)
            : null;
    }

    private static bool InOwnHalf(Color color, int square)
    {
        return color == Color.White ? square < 32 : square >= 32;
    }
}
