namespace Chess.Engine.Pieces;

/// <summary>
/// The rook: unlimited movement along ranks and files, and the piece that may
/// stand on the rook square of a castling move.
/// </summary>
public sealed class RookDefinition : PieceDefinition, ICastlingPartner
{
    private static readonly int[] Directions = [1, -1, 8, -8];

    /// <inheritdoc />
    public override char FenSymbol => 'r';

    /// <inheritdoc />
    public override char SanLetter => 'R';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSlide(state.Board, from, color, Directions, buffer);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return SlideAttacks(board, target, byColor, Directions);
    }
}
