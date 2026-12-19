using Chess.Engine;

namespace Chess.Variants.Atomic;

public sealed class AtomicEndCondition : IEndCondition
{
    private readonly StandardEndCondition _fallback = new();

    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var moverKing = state.Board.KingSquare(state.SideToMove.Opposite());
        var defenderKing = state.Board.KingSquare(state.SideToMove);
        if (moverKing < 0)
        {
            return GameResult.Win(state.SideToMove, GameResultReason.KingExploded);
        }
        if (defenderKing < 0)
        {
            return GameResult.Win(state.SideToMove.Opposite(), GameResultReason.KingExploded);
        }
        return _fallback.Evaluate(state, lastMove, legality, legalMoves);
    }
}
