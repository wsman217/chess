namespace Chess.Variants;

using Engine;

/// <summary>Generates the raw move candidates for the side to move.</summary>
public interface IPieceMovement
{
    /// <summary>
    /// Appends every pseudo-legal move for <see cref="GameState.SideToMove"/> to
    /// <paramref name="buffer"/>. Pseudo-legal means piece movement rules only:
    /// king safety, compulsory captures and similar constraints are applied later
    /// by <see cref="IMoveLegality"/> and move simulation.
    /// </summary>
    void GenerateMoves(GameState state, List<Move> buffer);
}