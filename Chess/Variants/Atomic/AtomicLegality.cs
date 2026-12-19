using Chess.Engine;

namespace Chess.Variants.Atomic;

public sealed class AtomicLegality : IMoveLegality
{
    public bool IsInCheck(GameState state, Color color)
    {
        var kingSquare = state.Board.KingSquare(color);
        if (kingSquare < 0)
        {
            return true;
        }
        return !IsThreatImmune(state.Board, kingSquare, color.Opposite()) 
               && AttackDetector.IsAttacked(state, kingSquare, color.Opposite());
    }

    public bool IsLegalAfterMove(GameState state, Color mover)
    {
        if (state.Board.KingSquare(mover) < 0)
        {
            return false;
        }
        if (state.Board.KingSquare(mover.Opposite()) < 0)
        {
            return true;
        }
        return !IsInCheck(state, mover);
    }

    public void PreFilter(GameState state, List<Move> moves)
    {
    }

    public static bool IsAttacked(GameState state, int square, Color byColor)
    {
        return !IsThreatImmune(state.Board, square, byColor) &&
               AttackDetector.IsAttacked(state, square, byColor);
    }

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
