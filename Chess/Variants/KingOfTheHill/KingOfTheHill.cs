using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.KingOfTheHill;

public sealed class KingOfTheHill : IVariant
{
    public static KingOfTheHill Instance { get; } = new();

    public string Id => "koth";
    public string Name => "King of the Hill";
    public string Description => "Reach the center with your king to win.";
    public bool RequiresSetup => false;
    
    public IGameSetup Setup => FenSetup.Standard;
    
    public PieceCatalog Pieces => StandardPieces.Catalog;
    
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new KothEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => InactivePhase.Instance;
}