namespace Chess.Variants;

using Engine;

/// <summary>
/// Builds the starting position from a FEN string parsed against the variant's
/// own piece catalog, so a variant registers its army as data — a formation may
/// span any number of ranks and use any pieces the catalog defines.
/// </summary>
public sealed class FenSetup(string fen) : IGameSetup
{
    public static FenSetup Standard { get; } = new(Fen.StandardPosition);

    public void Apply(GameState state, Random rng)
    {
        Fen.ReadInto(state, fen);
    }
}
