namespace Chess.Variants;

using Engine;

public sealed class PlacementSetup : IGameSetup
{
    public static PlacementSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        StandardSetup.Instance.Apply(state, rng);
        state.Castling = CastlingRights.None;
        state.Ext = new PlacementState();
    }
}