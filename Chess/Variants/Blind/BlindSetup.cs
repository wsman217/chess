using Chess.Engine;

namespace Chess.Variants;

public class BlindSetup : IGameSetup
{
    public static BlindSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        FenSetup.Standard.Apply(state, rng);
        state.Castling = CastlingRights.All;
        state.Ext = new PlacementState();
    }
}