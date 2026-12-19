namespace Chess.Engine.Pieces;

/// <summary>The bishop: unlimited movement along diagonals.</summary>
public sealed class BishopDefinition : PieceDefinition
{
    private static readonly int[] Directions = [7, -7, 9, -9];

    /// <inheritdoc />
    public override char FenSymbol => 'b';

    /// <inheritdoc />
    public override char SanLetter => 'B';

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
