namespace Chess.Variants;

using Engine;

public class StandardEndCondition : IEndCondition
{
    public virtual GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var moves = legalMoves();
        if (moves.Count == 0)
        {
            if (legality.IsInCheck(state, state.SideToMove))
                return GameResult.Win(state.SideToMove.Opposite(), GameResultReason.Checkmate);
            return GameResult.Draw(GameResultReason.Stalemate);
        }

        if (state.HalfmoveClock >= 100)
            return GameResult.Draw(GameResultReason.FiftyMove);
        return null;
    }
}