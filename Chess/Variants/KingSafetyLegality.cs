namespace Chess.Variants;

using Engine;

public sealed class KingSafetyLegality : IMoveLegality
{
    public bool IsInCheck(GameState state, Color color)
    {
        var kingSquare = state.Board.KingSquare(color);
        if (kingSquare < 0)
            return true;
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
}