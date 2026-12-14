namespace Chess.Engine;

/// <summary>
/// A piece that must be protected: losing it loses the game for its side.
/// Backs the board's king square cache and the rules that locate "the king"
/// without naming a piece type.
/// </summary>
public interface IRoyal;
