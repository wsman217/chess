namespace Chess.Variants;

using Engine;

/// <summary>Write access the engine exposes to capture effects so they can reshape the position.</summary>
public interface IPositionWriter
{
    /// <summary>The live position being modified; effects may read it to find nearby pieces.</summary>
    GameState State { get; }

    /// <summary>
    /// Writes a piece through the engine's change journal, so the write participates in the
    /// make/unmake cycle and is undone automatically when the move is rolled back.
    /// </summary>
    void SetPiece(int square, Piece piece);
}