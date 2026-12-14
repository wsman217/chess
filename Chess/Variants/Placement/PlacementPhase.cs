namespace Chess.Variants;

using Engine;

public sealed class PlacementPhase : IGamePhase
{
    public static PlacementPhase Instance { get; } = new();

    public bool TryGenerateMoves(GameState state, List<Move> buffer)
    {
        if (state.Ext is PlacementState placement && placement.SetupComplete)
            return false;
        return true;
    }
}