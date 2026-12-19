namespace Chess.Engine;

public static class AttackDetector
{
    public static bool IsAttacked(GameState state, int square, Color byColor)
    {
        if (square < 0)
            return false;

        var board = state.Board;
        var pieces = state.Pieces.All;
        for (var i = 0; i < pieces.Count; i++)
        {
            if (pieces[i].AttacksSquare(board, square, byColor))
            {
                return true;
            }
        }

        return false;
    }
}
