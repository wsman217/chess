using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Standard;

public sealed class StandardChess : IVariant
{
    public static StandardChess Instance { get; } = new();

    public string Id => "standard";
    public string Name => "Standard Chess";
    public string Description => "The classic game of chess.";
    public bool RequiresSetup => false;
    
    public IGameSetup Setup => FenSetup.Standard;
    
    public PieceCatalog Pieces => StandardPieces.Catalog;
    
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => InactivePhase.Instance;
}