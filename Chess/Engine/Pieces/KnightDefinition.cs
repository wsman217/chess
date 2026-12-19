namespace Chess.Engine.Pieces;

/// <summary>The knight: an L-shaped jump over any occupancy.</summary>
public sealed class KnightDefinition : PieceDefinition
{
    private static readonly int[] Offsets = [6, 15, 17, 10, -6, -15, -17, -10];

    /// <inheritdoc />
    public override char FenSymbol => 'n';

    /// <inheritdoc />
    public override char SanLetter => 'N';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSteps(state.Board, from, color, Offsets, 2, buffer);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return StepsAttack(board, target, byColor, Offsets, 2);
    }
}
