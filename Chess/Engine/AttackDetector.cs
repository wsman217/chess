namespace Chess.Engine;

public static class AttackDetector
{
    public static bool IsAttacked(GameState state, int square, Color byColor)
    {
        if (square < 0)
            return false;

        var board = state.Board;
        return state.Pieces.All.Any(def => def.AttacksSquare(board, square, byColor));
    }
}