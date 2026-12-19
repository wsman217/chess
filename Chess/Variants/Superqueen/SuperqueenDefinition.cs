using Chess.Engine;

namespace Chess.Variants.Superqueen;

/// <summary>
/// The superqueen: every queen move plus every knight jump — it slides along
/// ranks, files and diagonals and leaps in an L.
/// </summary>
public sealed class SuperqueenDefinition : PieceDefinition
{
    private static readonly int[] DiagonalDirections = [7, -7, 9, -9];
    private static readonly int[] StraightDirections = [1, -1, 8, -8];
    private static readonly int[] KnightOffsets = [6, 15, 17, 10, -6, -15, -17, -10];

    /// <inheritdoc />
    public override char FenSymbol => 's';

    /// <inheritdoc />
    public override char SanLetter => 'A';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSlide(state.Board, from, color, DiagonalDirections, buffer);
        GenerateSlide(state.Board, from, color, StraightDirections, buffer);
        GenerateSteps(state.Board, from, color, KnightOffsets, 2, buffer);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return SlideAttacks(board, target, byColor, DiagonalDirections)
               || SlideAttacks(board, target, byColor, StraightDirections)
               || StepsAttack(board, target, byColor, KnightOffsets, 2);
    }
}
