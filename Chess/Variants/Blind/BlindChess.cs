using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Blind;

public sealed class BlindChess : IVariant
{
    public static BlindChess Instance { get; } = new();

    public string Id => "blind";
    public string Name => "Blind Chess";
    public string Description => "You can see where your opponents pieces are but not what the pieces are.";
    public bool RequiresSetup => true;

    public IGameSetup Setup => BlindSetup.Instance;
    public ISetupRules SetupRules { get; } = new TraySetupRules(requiresFullPlacement: true);

    public PieceCatalog Pieces => StandardPieces.Catalog;

    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality => new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;

    public IGamePhase Phase => InactivePhase.Instance;
    public IBoardView BoardView => BlindView.Instance;
}
