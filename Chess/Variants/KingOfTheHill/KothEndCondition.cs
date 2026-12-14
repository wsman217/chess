namespace Chess.Variants;

using Engine;

public sealed class KothEndCondition : IEndCondition
{
    private static readonly int[] HillSquares = { 27, 28, 35, 36 };
    private readonly StandardEndCondition _fallback = new();

    // The hill belongs to whoever just moved, hence SideToMove.Opposite(): this runs after
    // the side to move has already flipped. Checked before the standard no-moves rules so
    // reaching the center wins even if the position would otherwise be stalemate.
    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var mover = state.SideToMove.Opposite();
        var kingSquare = state.Board.KingSquare(mover);
        foreach (var hill in HillSquares)
            if (kingSquare == hill)
                return GameResult.Win(mover, GameResultReason.KingOnHill);

        return _fallback.Evaluate(state, lastMove, legality, legalMoves);
    }
}