namespace Chess.Engine.Pieces;

/// <summary>
/// The king: one square in any direction, and the royal piece whose loss ends
/// the game — castling and check detection find it through <see cref="IRoyal"/>.
/// </summary>
public sealed class KingDefinition : PieceDefinition, IRoyal
{
    private static readonly int[] Offsets = [1, -1, 8, -8, 7, -7, 9, -9];

    /// <inheritdoc />
    public override char FenSymbol => 'k';

    /// <inheritdoc />
    public override char SanLetter => 'K';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSteps(state.Board, from, color, Offsets, 1, buffer);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return StepsAttack(board, target, byColor, Offsets, 1);
    }
}
