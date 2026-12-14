namespace Chess.Engine;

/// <summary>
/// A piece allowed to stand on the rook square of a castling move. Variants
/// whose castling partner is not a standard rook mark their own piece instead
/// of changing the castling rules.
/// </summary>
public interface ICastlingPartner;
