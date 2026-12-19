namespace Chess.Variants;

using Engine;

/// <summary>Decides whether a game has finished after a move.</summary>
public interface IEndCondition
{
    /// <summary>
    /// Evaluates the position reached by <paramref name="lastMove"/> and returns the result,
    /// or null when play continues. <paramref name="legalMoves"/> is a lazy source so checks
    /// that run first (e.g. an exploded or promoted king) can end the game without paying for
    /// move generation that would be discarded anyway.
    /// </summary>
    GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves);
}
