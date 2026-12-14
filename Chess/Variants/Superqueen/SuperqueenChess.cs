namespace Chess.Variants;

using Engine;

/// <summary>
/// Standard chess with two swapped pieces: each queen becomes a superqueen
/// (queen + knight) and each rook becomes a short rook (at most four squares
/// per move). Castling, promotion and every other rule play as usual — the
/// variant changes only which pieces the board is filled with.
/// </summary>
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

    public PieceCatalog Pieces { get; } = BuildPieces();

    public IPieceMovement Movement { get; } = new StandardMovement();

    public IMoveLegality Legality { get; } = new KingSafetyLegality();

    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;

    public IEndCondition EndCondition { get; } = new StandardEndCondition();

    public IGamePhase Phase => InactivePhase.Instance;

    // The pawn promotes into this variant's own queen and rook slots, so the
    // catalog's two new pieces are built first and handed to both the pawn
    // and the catalog itself.
    private static PieceCatalog BuildPieces()
    {
        var shortRook = new ShortRookDefinition();
        var superqueen = new SuperqueenDefinition();
        return new PieceCatalog([
            new PawnDefinition([
                superqueen,
                shortRook,
                StandardPieces.Bishop,
                StandardPieces.Knight]),
            StandardPieces.Knight,
            StandardPieces.Bishop,
            shortRook,
            superqueen,
            StandardPieces.King]);
    }
}
