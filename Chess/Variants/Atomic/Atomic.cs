using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Atomic;

public sealed class Atomic : IVariant
{
    public static Atomic Instance { get; } = new();

    public string Id => "atomic";
    public string Name => "Atomic";
    public string Description => "Captures explode, taking nearby pieces with them.";
    public bool RequiresSetup => false;
    
    public IGameSetup Setup => FenSetup.Standard;

    public PieceCatalog Pieces { get; } = new([
        new AtomicPawnDefinition([
            StandardPieces.Queen,
            StandardPieces.Rook,
            StandardPieces.Bishop,
            StandardPieces.Knight
        ]),
        StandardPieces.Knight,
        StandardPieces.Bishop,
        StandardPieces.Rook,
        StandardPieces.Queen,
        StandardPieces.King
    ]);

    public IPieceMovement Movement { get; } = new StandardMovement(attackCheck: AtomicLegality.IsAttacked);
    public IMoveLegality Legality { get; } = new AtomicLegality();
    public IEndCondition EndCondition { get; } = new AtomicEndCondition();
    public ICaptureEffect CaptureEffect => AtomicCaptureEffect.Instance;

    public IGamePhase Phase => InactivePhase.Instance;
}