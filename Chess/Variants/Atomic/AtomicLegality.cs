namespace Chess.Variants;

using Engine;

public sealed class AtomicLegality : IMoveLegality
{
    public bool IsInCheck(GameState state, Color color)
    {
        var kingSquare = state.Board.KingSquare(color);
        if (kingSquare < 0)
            return true;
        if (IsThreatImmune(state.Board, kingSquare, color.Opposite()))
            return false;
        return AttackDetector.IsAttacked(state.Board, kingSquare, color.Opposite());
    }

    public bool IsLegalAfterMove(GameState state, Color mover)
    {
        if (state.Board.KingSquare(mover) < 0)
            return false;
        if (state.Board.KingSquare(mover.Opposite()) < 0)
            return true;
        return !IsInCheck(state, mover);
    }

    public void PreFilter(GameState state, List<Move> moves)
    {
    }

    public static bool IsAttacked(Board board, int square, Color byColor)
    {
        return !IsThreatImmune(board, square, byColor) &&
               AttackDetector.IsAttacked(board, square, byColor);
    }

    // In atomic a piece standing next to the enemy king cannot deliver check: capturing it
    // would explode the enemy king too, so the attack is mutually suicidal and simply does
    // not count. This is why kings may stand on adjacent squares in this variant.
    private static bool IsThreatImmune(Board board, int square, Color byColor)
    {
        var enemyKing = board.KingSquare(byColor);
        return enemyKing >= 0 && IsAdjacent(enemyKing, square);
    }

    private static bool IsAdjacent(int first, int second)
    {
        return Math.Abs(Squares.File(first) - Squares.File(second)) <= 1 &&
               Math.Abs(Squares.Rank(first) - Squares.Rank(second)) <= 1;
    }
}