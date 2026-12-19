using Chess.Engine;

namespace Chess.Variants.PlacementChess;

public sealed class PlacementPhase : IGamePhase
{
    public static PlacementPhase Instance { get; } = new();

    public bool TryGenerateMoves(GameState state, List<Move> buffer)
    {
        return state.ExtraState is not PlacementState { SetupComplete: true };
    }
}
