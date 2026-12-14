namespace Chess.Variants;

using Engine;

/// <summary>Places the starting position for a variant.</summary>
public interface IGameSetup
{
    /// <summary>
    /// Populates <paramref name="state"/> with the variant's initial pieces, castling rights
    /// and extension state. <paramref name="rng"/> is supplied for variants whose setup is
    /// random (Chess960); deterministic setups may ignore it.
    /// </summary>
    void Apply(GameState state, Random rng);
}