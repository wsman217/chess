namespace Chess.Engine;

using Variants;

/// <summary>
/// Extra state a variant keeps alongside the board, such as check counts (three-check)
/// or setup progress (placement). Cloned whenever a move is simulated so trial results
/// never leak into the real game.
/// </summary>
public interface IGameStateExtra
{
    /// <summary>Deep copy used by the engine while simulating a candidate move.</summary>
    IGameStateExtra Clone();

    /// <summary>
    /// Called after a move has been fully applied and <see cref="GameState.SideToMove"/> has
    /// already flipped, so <paramref name="move"/> is the move that was just made by the
    /// player who is no longer on move.
    /// </summary>
    void OnMoveApplied(GameState state, Move move, IMoveLegality legality);
}
