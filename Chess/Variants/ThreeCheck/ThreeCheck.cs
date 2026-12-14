namespace Chess.Variants;

using Engine;

public sealed class ThreeCheck : IVariant
{
    public static ThreeCheck Instance { get; } = new();

    public string Id => "three-check";
    public string Name => "Three-Check";
    public string Description => "Give three checks to win.";
    public bool RequiresSetup => false;
    public IGameSetup Setup => ThreeCheckSetup.Instance;
    public PieceCatalog Pieces => StandardPieces.Catalog;
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new ThreeCheckEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}