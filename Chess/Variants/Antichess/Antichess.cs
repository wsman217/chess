namespace Chess.Variants;

using Engine;

public sealed class Antichess : IVariant
{
    public static Antichess Instance { get; } = new();

    public string Id => "antichess";
    public string Name => "Antichess";
    public string Description => "Lose all your pieces to win. Captures are compulsory.";
    public bool RequiresSetup => false;

    // Same army as standard, but with no castling rights in the starting FEN.
    public IGameSetup Setup { get; } =
        new FenSetup("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w - - 0 1");

    // Antichess promotes to kings as well, so it registers a pawn whose
    // targets differ from the standard one.
    public PieceCatalog Pieces { get; } = new([
        new PawnDefinition([
            StandardPieces.Queen,
            StandardPieces.Rook,
            StandardPieces.Bishop,
            StandardPieces.Knight,
            StandardPieces.King]),
        StandardPieces.Knight,
        StandardPieces.Bishop,
        StandardPieces.Rook,
        StandardPieces.Queen,
        StandardPieces.King]);

    public IPieceMovement Movement { get; } =
        new StandardMovement(allowCastling: false);

    public IMoveLegality Legality { get; } = new AntichessLegality();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new AntichessEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}