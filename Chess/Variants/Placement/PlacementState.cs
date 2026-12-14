namespace Chess.Variants;

using Engine;

public sealed class PlacementState : IGameStateExt
{
    public bool SetupComplete { get; set; }

    public IGameStateExt Clone()
    {
        return new PlacementState { SetupComplete = SetupComplete };
    }

    public void OnMoveApplied(GameState state, Move move, IMoveLegality legality)
    {
    }
}