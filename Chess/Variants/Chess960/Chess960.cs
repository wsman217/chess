using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Chess960;

public sealed class Chess960 : IVariant
{
    public static Chess960 Instance { get; } = new();

    public string Id => "chess960";
    public string Name => "Chess960";
    public string Description => "Random back rank with standard rules.";
    public bool RequiresSetup => false;
    
    public IGameSetup Setup => Chess960Setup.Instance;
    
    public PieceCatalog Pieces => StandardPieces.Catalog;
    
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => InactivePhase.Instance;
}