namespace Chess.Variants;

using Engine;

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
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new KothEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}