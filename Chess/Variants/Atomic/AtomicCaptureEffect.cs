using Chess.Engine;

namespace Chess.Variants.Atomic;

public sealed class AtomicCaptureEffect : ICaptureEffect
{
    public static AtomicCaptureEffect Instance { get; } = new();

    private static readonly int[] Offsets = [1, -1, 8, -8, 7, -7, 9, -9];

    public bool Apply(IPositionWriter writer, Move move)
    {
        if (!move.IsCapture)
        {
            return false;
        }

        var board = writer.State.Board;
        var removed = false;
        if (!board[move.To].IsEmpty)
        {
            writer.SetPiece(move.To, Piece.Empty);
            removed = true;
        }

        var file = Squares.File(move.To);
        foreach (var offset in Offsets)
        {
            var square = move.To + offset;
            if ((uint)square >= Squares.Count)
            {
                continue;
            }
            
            if (Math.Abs(Squares.File(square) - file) > 1)
            {
                continue;
            }
            
            var piece = board[square];
            if (piece.IsEmpty || piece.Def is IExplosionExempt)
            {
                continue;
            }
            writer.SetPiece(square, Piece.Empty);
            removed = true;
        }

        return removed;
    }
}