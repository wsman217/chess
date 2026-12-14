namespace Chess.Variants;

using Engine;

/// <summary>
/// Fog of war: standard chess rules, but each side only sees the squares its
/// own pieces attack (plus the squares those pieces stand on). Everything
/// outside that vision is removed from that player's view of the game.
/// </summary>
public sealed class FogChess : IVariant
{
    public static FogChess Instance { get; } = new();

    public string Id => "fog";
    public string Name => "Fog of War";

    public string Description =>
        "Only squares your pieces attack are visible; hidden squares are masked from your view.";

    public bool RequiresSetup => false;
    public IGameSetup Setup => FenSetup.Standard;
    public PieceCatalog Pieces => StandardPieces.Catalog;
    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
    public IBoardView BoardView => FogView.Instance;
}