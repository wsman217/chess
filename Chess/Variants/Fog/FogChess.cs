using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Fog;

// TODO come back to fog of war chess and reimplement it to better match normal fog of war with no checks, checkmate,
//  or stalemate. The game just ends when a king is captured. This also means we can bring castling into fog of war.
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
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    
    public IGamePhase Phase => InactivePhase.Instance;
    public IBoardView BoardView => FogView.Instance;
}