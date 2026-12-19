using Chess.Engine;

namespace Chess.Variants.ThreeCheck;

public sealed class ThreeCheckSetup : IGameSetup
{
    public static ThreeCheckSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        FenSetup.Standard.Apply(state, rng);
        state.ExtraState = new ThreeCheckState();
    }
}
