namespace Chess.Engine.Pieces;

/// <summary>The queen: unlimited movement along ranks, files and diagonals.</summary>
public sealed class QueenDefinition : PieceDefinition
{
    private static readonly int[] DiagonalDirections = [7, -7, 9, -9];
    private static readonly int[] StraightDirections = [1, -1, 8, -8];

    /// <inheritdoc />
    public override char FenSymbol => 'q';

    /// <inheritdoc />
    public override char SanLetter => 'Q';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSlide(state.Board, from, color, DiagonalDirections, buffer);
        GenerateSlide(state.Board, from, color, StraightDirections, buffer);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return SlideAttacks(board, target, byColor, DiagonalDirections)
               || SlideAttacks(board, target, byColor, StraightDirections);
    }
}
