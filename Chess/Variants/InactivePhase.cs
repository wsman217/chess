namespace Chess.Variants;

using Engine;

public sealed class InactivePhase : IGamePhase
{
    public static InactivePhase Instance { get; } = new();

    public bool TryGenerateMoves(GameState state, List<Move> buffer)
    {
        return false;
    }
}