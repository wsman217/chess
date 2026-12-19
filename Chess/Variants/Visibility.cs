using Chess.Engine;

namespace Chess.Variants;

public static class Visibility
{
    public static bool CanSee(GameState state, Color viewer, int square)
    {
        return IsOwnPiece(state, viewer, square) || AttackDetector.IsAttacked(state, square, viewer);
    }

    public static bool IsOwnPiece(GameState state, Color viewer, int square)
    {
        var piece = state.Board[square];
        return !piece.IsEmpty && piece.Color == viewer;
    }
}
