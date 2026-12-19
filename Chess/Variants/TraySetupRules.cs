using Chess.Variants.PlacementChess;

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
public sealed class TraySetupRules(bool requiresFullPlacement) : ISetupRules
{
    /// <summary>Every own piece standing on its own half may move to any empty square of that half.</summary>
    public IReadOnlyList<Move> Generate(GameState state, Color seat)
    {
        var moves = new List<Move>();
        for (var from = 0; from < Squares.Count; from++)
        {
            if (!InOwnHalf(seat, from))
            {
                continue;
            }
            var piece = state.Board[from];
            if (piece.IsEmpty || piece.Color != seat)
            {
                continue;
            }
            for (var to = 0; to < Squares.Count; to++)
            {
                if (to == from || !InOwnHalf(seat, to) || !state.Board[to].IsEmpty)
                {
                    continue;
                }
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

        if (!Generate(state, seat).Any(candidate => candidate.SameAction(move)))
        {
            return false;
        }
        
        var piece = state.Board[move.From];
        state.RecordSet(move.From, Piece.Empty);
        state.RecordSet(move.To, piece);
        return true;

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
        {
            return null;
        }
        
        if (requiresFullPlacement && tray.Count > 0)
        {
            return "Place all your pieces before finishing setup.";
        }
        
        return tray.Any(def => def is IRoyal) ? "Place your king before finishing setup." : null;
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
        if (state.ExtraState is PlacementState placement)
            placement.SetupComplete = true;
    }
    
    private static bool TryPlace(GameState state, Color seat, int square, PieceDefinition def)
    {
        if (!InOwnHalf(seat, square) || !state.Board[square].IsEmpty)
        {
            return false;
        }
        
        var tray = MutableTray(state, seat);
        if (tray == null)
        {
            return false;
        }
        
        var index = tray.IndexOf(def);
        if (index < 0)
        {
            return false;
        }
        
        tray.RemoveAt(index);
        state.RecordSet(square, new Piece(seat, def));
        return true;
    }

    private static bool TryReturn(GameState state, Color seat, int square)
    {
        if (!InOwnHalf(seat, square))
        {
            return false;
        }
        
        var piece = state.Board[square];
        if (piece.IsEmpty || piece.Color != seat)
        {
            return false;
        }
        
        var tray = MutableTray(state, seat);
        if (tray == null)
        {
            return false;
        }
        
        tray.Add(piece.Def!);
        state.RecordSet(square, Piece.Empty);
        return true;
    }

    private static List<PieceDefinition>? MutableTray(GameState state, Color seat)
    {
        return state.ExtraState is PlacementState { UsesTray: true } placement
            ? placement.TrayOf(seat)
            : null;
    }

    private static bool InOwnHalf(Color color, int square)
    {
        return color.IsWhite() ? square < 32 : square >= 32;
    }
}