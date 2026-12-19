using Chess.Engine;

namespace Chess.Variants.Superqueen;

/// <summary>
/// The short rook: a rook that may travel at most four squares per move —
/// still enough to castle, too short for a full-file sweep. It keeps
/// <see cref="ICastlingPartner"/>, so castling works exactly as with a
/// standard rook.
/// </summary>
public sealed class ShortRookDefinition : PieceDefinition, ICastlingPartner
{
    private const int MaxDistance = 4;

    private static readonly int[] Directions = { 1, -1, 8, -8 };

    /// <inheritdoc />
    public override char FenSymbol => 'a';

    /// <inheritdoc />
    public override char SanLetter => 'R';

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        GenerateSlide(state.Board, from, color, Directions, buffer, MaxDistance);
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        return SlideAttacks(board, target, byColor, Directions, MaxDistance);
    }
}
