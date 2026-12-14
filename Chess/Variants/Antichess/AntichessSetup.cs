namespace Chess.Variants;

using Engine;

public sealed class AntichessSetup : IGameSetup
{
    public static AntichessSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        StandardSetup.Instance.Apply(state, rng);
        state.Castling = CastlingRights.None;
    }
}