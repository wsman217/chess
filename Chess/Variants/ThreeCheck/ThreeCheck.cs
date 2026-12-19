using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.ThreeCheck;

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
    public IEndCondition EndCondition { get; } = new ThreeCheckEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => InactivePhase.Instance;
}