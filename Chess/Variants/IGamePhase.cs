namespace Chess.Variants;

using Engine;

/// <summary>
/// Lets a variant take over move generation for part of the game, such as the placement
/// setup phase where players rearrange their own pieces instead of playing turns.
/// </summary>
public interface IGamePhase
{
    /// <summary>
    /// Returns true when this phase handles move generation itself — possibly producing no
    /// moves at all, as during setup — which stops the engine from falling back to
    /// <see cref="IPieceMovement.GenerateMoves"/>. Returns false to use normal movement.
    /// </summary>
    bool TryGenerateMoves(GameState state, List<Move> buffer);
}