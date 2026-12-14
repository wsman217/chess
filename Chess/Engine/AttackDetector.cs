namespace Chess.Engine;

// Attacks are detected by walking outward from the target square instead of generating each
// enemy piece's moves, which keeps the per-candidate check test in move simulation cheap.
// A step is also rejected when the offset would wrap from the h-file to the a-file, since
// square arithmetic alone cannot tell an edge crossing from a real neighboring square.
public static class AttackDetector
{
    private static readonly int[] KnightOffsets = { 6, 15, 17, 10, -6, -15, -17, -10 };
    private static readonly int[] KingOffsets = { 1, -1, 8, -8, 7, -7, 9, -9 };
    private static readonly int[] DiagonalDirections = { 7, -7, 9, -9 };
    private static readonly int[] StraightDirections = { 1, -1, 8, -8 };

    public static bool IsAttacked(Board board, int square, Color byColor, bool includeKings = true)
    {
        if (square < 0)
            return false;

        var file = Squares.File(square);
        var rank = Squares.Rank(square);

        // Pawns attack diagonally forward from their own perspective, so from the target's
        // point of view the attacker sits one rank back on the attacking color's side.
        var pawnRank = byColor == Color.White ? rank - 1 : rank + 1;
        if (pawnRank is >= 0 and < 8)
        {
            if (IsPawnAttacking(board, file - 1, pawnRank, byColor))
                return true;
            if (IsPawnAttacking(board, file + 1, pawnRank, byColor))
                return true;
        }

        foreach (var offset in KnightOffsets)
        {
            var target = square + offset;
            if (!IsStepTarget(square, target))
                continue;
            var attacker = board[target];
            if (attacker.Type == PieceType.Knight && attacker.Color == byColor)
                return true;
        }

        if (includeKings)
            foreach (var offset in KingOffsets)
            {
                var target = square + offset;
                if (!IsStepTarget(square, target))
                    continue;
                var attacker = board[target];
                if (attacker.Type == PieceType.King && attacker.Color == byColor)
                    return true;
            }

        if (IsAttackedBySlider(board, square, byColor, DiagonalDirections, PieceType.Bishop))
            return true;
        if (IsAttackedBySlider(board, square, byColor, StraightDirections, PieceType.Rook))
            return true;
        if (IsAttackedBySlider(board, square, byColor, DiagonalDirections, PieceType.Queen))
            return true;
        return IsAttackedBySlider(board, square, byColor, StraightDirections, PieceType.Queen);
    }

    private static bool IsPawnAttacking(Board board, int file, int rank, Color byColor)
    {
        if (file is < 0 or > 7)
            return false;
        var attacker = board[Squares.Make(file, rank)];
        return attacker.Type == PieceType.Pawn && attacker.Color == byColor;
    }

    // Bounds check plus file-wrap guard: offsets such as +7 or -9 can cross a board edge
    // and land on the opposite file of an adjacent rank, which is not a legal step.
    private static bool IsStepTarget(int from, int to)
    {
        if ((uint)to >= Squares.Count)
            return false;
        return Math.Abs(Squares.File(from) - Squares.File(to)) <= 2;
    }

    // Slides one direction at a time and stops at the first piece. The per-step file
    // comparison detects wrap-around: a jump of more than one file means the offset
    // crossed the board edge, so no attacker can be found beyond it. The first blocker
    // counts only if it is the wanted piece type (bishop/rook/queen on this ray).
    private static bool IsAttackedBySlider(
        Board board,
        int square,
        Color byColor,
        int[] directions,
        PieceType pieceType)
    {
        foreach (var direction in directions)
        {
            var target = square + direction;
            var lastFile = Squares.File(square);
            while ((uint)target < Squares.Count)
            {
                var file = Squares.File(target);
                if (Math.Abs(file - lastFile) > 1)
                    break;
                lastFile = file;
                var occupant = board[target];
                if (!occupant.IsEmpty)
                {
                    if (occupant.Color == byColor && occupant.Type == pieceType)
                        return true;
                    break;
                }

                target += direction;
            }
        }

        return false;
    }
}