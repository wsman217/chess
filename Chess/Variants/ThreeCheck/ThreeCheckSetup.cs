namespace Chess.Variants;

using Engine;

public sealed class ThreeCheckSetup : IGameSetup
{
    public static ThreeCheckSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        StandardSetup.Instance.Apply(state, rng);
        state.Ext = new ThreeCheckState();
    }
}