using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Superqueen;

public sealed class SuperqueenChess : IVariant
{
   public static SuperqueenChess Instance { get; } = new();

    public string Id => "superqueen";
    public string Name => "Superqueen & Short Rook";
    public string Description =>
        "Queens also jump like knights; rooks can only slide four squares at a time.";
    public bool RequiresSetup => false;

    public IGameSetup Setup { get; } = new FenSetup(
        "anbskbna/pppppppp/8/8/8/8/PPPPPPPP/ANBSKBNA w KQkq - 0 1");

    public PieceCatalog Pieces { get; } = new([
        new PawnDefinition([
            Superqueen,
            ShortRook,
            StandardPieces.Bishop,
            StandardPieces.Knight
        ]),
        StandardPieces.Knight,
        StandardPieces.Bishop,
        ShortRook,
        Superqueen,
        StandardPieces.King
    ]);

    public IPieceMovement Movement { get; } = new StandardMovement();
    public IMoveLegality Legality { get; } = new KingSafetyLegality();
    public IEndCondition EndCondition { get; } = new StandardEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;

    public IGamePhase Phase => InactivePhase.Instance;
    
    private static readonly ShortRookDefinition ShortRook = new();
    private static readonly SuperqueenDefinition Superqueen = new();
}