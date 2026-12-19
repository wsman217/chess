using Chess.Engine;

namespace Chess.Variants.KingOfTheHill;

public sealed class KothEndCondition : IEndCondition
{
    private static readonly int[] HillSquares = [27, 28, 35, 36];
    private readonly StandardEndCondition _fallback = new();
    
    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var mover = state.SideToMove.Opposite();
        var kingSquare = state.Board.KingSquare(mover);
        return HillSquares.Any(hill => kingSquare == hill) 
            ? GameResult.Win(mover, GameResultReason.KingOnHill)
            : _fallback.Evaluate(state, lastMove, legality, legalMoves);
    }
}