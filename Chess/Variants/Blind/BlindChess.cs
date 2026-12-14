namespace Chess.Variants;

public sealed class BlindChess : IVariant
{
    public static BlindChess Instance { get; } = new();

    public string Id => "blind";
    public string Name => "Blind Chess";
    public string Description => "You can see where your opponents pieces are but not what the pieces are.";

    public bool RequiresSetup => true;
    public IGameSetup Setup => BlindSetup.Instance;
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality => new KingSafetyLegality();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
    public IBoardView BoardView => BlindView.Instance;
}