namespace Chess.Variants;

using Engine;

/// <summary>
/// Builds the starting position from a FEN string parsed against the variant's
/// own piece catalog, so a variant registers its army as data — a formation may
/// span any number of ranks and use any pieces the catalog defines.
/// </summary>
public sealed class FenSetup : IGameSetup
{
    public static FenSetup Standard { get; } = new(Fen.StartPosition);

    private readonly string _fen;

    public FenSetup(string fen)
    {
        _fen = fen;
    }

    public void Apply(GameState state, Random rng)
    {
        Fen.ReadInto(state, _fen);
    }
}
