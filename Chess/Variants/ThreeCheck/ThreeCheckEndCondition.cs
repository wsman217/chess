using Chess.Engine;

namespace Chess.Variants.ThreeCheck;

public sealed class ThreeCheckEndCondition : IEndCondition
{
    private readonly StandardEndCondition _fallback = new();

    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        if (state.ExtraState is ThreeCheckState checks)
        {

            if (checks.WhiteChecks >= 3)
            {
                return GameResult.Win(Color.White, GameResultReason.ThreeChecks);
            }
            if (checks.BlackChecks >= 3)
            {
                return GameResult.Win(Color.Black, GameResultReason.ThreeChecks);
            }
        }

        return _fallback.Evaluate(state, lastMove, legality, legalMoves);
    }
}
