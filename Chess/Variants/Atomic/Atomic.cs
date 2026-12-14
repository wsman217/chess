namespace Chess.Variants;

using Engine;

public sealed class Atomic : IVariant
{
    public static Atomic Instance { get; } = new();

    public string Id => "atomic";
    public string Name => "Atomic";
    public string Description => "Captures explode, taking nearby pieces with them.";
    public bool RequiresSetup => false;
    public IGameSetup Setup => StandardSetup.Instance;

    public IPieceMovement Movement { get; } =
        new StandardMovement(attackCheck: AtomicLegality.IsAttacked);

    public IMoveLegality Legality { get; } = new AtomicLegality();
    public ICaptureEffect CaptureEffect { get; } = AtomicCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new AtomicEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}