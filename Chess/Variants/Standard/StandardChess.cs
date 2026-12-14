namespace Chess.Variants;

using Engine;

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
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}