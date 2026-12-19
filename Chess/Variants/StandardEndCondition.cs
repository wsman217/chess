namespace Chess.Variants;

using Engine;

public class StandardEndCondition : IEndCondition
{
    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var moves = legalMoves();
        if (moves.Count != 0)
        {
            return state.HalfMoveClock >= 100 ? GameResult.Draw(GameResultReason.FiftyMove) : null;
        }
        
        return legality.IsInCheck(state, state.SideToMove) 
            ? GameResult.Win(state.SideToMove.Opposite(), GameResultReason.Checkmate) 
            : GameResult.Draw(GameResultReason.Stalemate);
    }
}