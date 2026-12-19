using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Antichess;

public sealed class Antichess : IVariant
{
    public static Antichess Instance { get; } = new();

    public string Id => "antichess";
    public string Name => "Antichess";
    public string Description => "Lose all your pieces to win. Captures are compulsory.";
    public bool RequiresSetup => false;

    public IGameSetup Setup { get; } = new FenSetup("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w - - 0 1");

    public PieceCatalog Pieces { get; } = new([
        new PawnDefinition([
            StandardPieces.Queen,
            StandardPieces.Rook,
            StandardPieces.Bishop,
            StandardPieces.Knight,
            StandardPieces.King
        ]),
        StandardPieces.Knight,
        StandardPieces.Bishop,
        StandardPieces.Rook,
        StandardPieces.Queen,
        StandardPieces.King
    ]);

    public IPieceMovement Movement { get; } = new StandardMovement(allowCastling: false);
    public IMoveLegality Legality { get; } = new AntichessLegality();
    public IEndCondition EndCondition { get; } = new AntichessEndCondition();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;

    public IGamePhase Phase => InactivePhase.Instance;
}
