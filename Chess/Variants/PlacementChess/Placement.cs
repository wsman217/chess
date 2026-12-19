using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.PlacementChess;

public sealed class Placement : IVariant
{
    public static Placement Instance { get; } = new();

    public string Id => "placement";
    public string Name => "Placement Chess";
    public string Description => "Secretly arrange your army, then play begins.";
    public bool RequiresSetup => true;
    
    public ISetupRules SetupRules { get; } = new TraySetupRules(requiresFullPlacement: true);
    public IGameSetup Setup => PlacementSetup.Instance;
    
    public PieceCatalog Pieces => StandardPieces.Catalog;
    
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => PlacementPhase.Instance;
}