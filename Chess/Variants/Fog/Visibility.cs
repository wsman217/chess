namespace Chess.Variants;

using Engine;

// Vision rule shared by hidden-information variants: a square can be seen when
// one of the viewer's own pieces stands on it or attacks it. AttackDetector
// walks each ray outwards and stops at the first blocker, so a slider reveals
// its line up to and including that blocker and nothing beyond it, while
// knights, kings and pawns reveal their own square plus their attacked squares.
public static class Visibility
{
    public static bool CanSee(GameState state, Color viewer, int square)
    {
        return IsOwnPiece(state, viewer, square) ||
               AttackDetector.IsAttacked(state.Board, square, viewer);
    }

    private static bool IsOwnPiece(GameState state, Color viewer, int square)
    {
        var piece = state.Board[square];
        return !piece.IsEmpty && piece.Color == viewer;
    }
}