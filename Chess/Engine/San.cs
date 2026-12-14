namespace Chess.Engine;

using Variants;

/// <summary>
/// Standard algebraic notation. The move body (piece letter, disambiguation,
/// capture marker, promotion) is derived from the position before the move is
/// applied, so it can reuse the legal list that was just matched; the check and
/// mate suffix needs the position after it. Variant behaviour falls out of the
/// inputs rather than special cases: antichess never suffixes because its
/// legality reports no checks, and an exploded king short-circuits the suffix so
/// atomic wins never print a check marker.
/// </summary>
public static class San
{
    /// <summary>
    /// Notation for <paramref name="move"/> as it stands in <paramref name="before"/>,
    /// without the check/mate suffix.
    /// </summary>
    public static string Generate(GameState before, Move move, IReadOnlyList<Move> legalBefore)
    {
        if (move.IsPlacement || move.From < 0)
            return "";

        if ((move.Flags & MoveFlags.Castle) != 0)
            return Squares.File(move.To) == 6 ? "O-O" : "O-O-O";

        var piece = before.Board[move.From];
        var capture = (move.Flags & MoveFlags.Capture) != 0;
        var target = Squares.Name(move.To);

        if (piece.Type == PieceType.Pawn)
        {
            var body = capture
                ? $"{(char)('a' + Squares.File(move.From))}x{target}"
                : target;
            return move.Promotion == PieceType.None
                ? body
                : body + "=" + Letter(move.Promotion);
        }

        var marker = capture ? "x" : "";
        return Letter(piece.Type) + Disambiguate(before, move, legalBefore, piece) + marker + target;
    }

    /// <summary>
    /// "+" when the side to move is in check and has a reply, "#" when it has
    /// none, and nothing otherwise. <paramref name="legalReplies"/> is only
    /// invoked once a check is actually established, so the extra move
    /// generation costs nothing in the common case.
    /// </summary>
    public static string Suffix(
        GameState after,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalReplies)
    {
        var defender = after.SideToMove;
        if (after.Board.KingSquare(defender) < 0)
            return "";
        if (!legality.IsInCheck(after, defender))
            return "";
        return legalReplies().Count == 0 ? "#" : "+";
    }

    // A move is ambiguous when another piece of the same type could reach the
    // same square: name the file when no rival shares it, otherwise the rank,
    // otherwise both. The mover's own castling move is excluded because it
    // shares the king's origin square and is written O-O anyway.
    private static string Disambiguate(
        GameState before,
        Move move,
        IReadOnlyList<Move> legalBefore,
        Piece piece)
    {
        var rival = false;
        var sameFile = false;
        var sameRank = false;
        foreach (var other in legalBefore)
        {
            if (other.From == move.From || other.To != move.To || other.IsPlacement)
                continue;
            if ((other.Flags & MoveFlags.Castle) != 0)
                continue;

            var candidate = before.Board[other.From];
            if (candidate.Type != piece.Type || candidate.Color != piece.Color)
                continue;

            rival = true;
            if (Squares.File(other.From) == Squares.File(move.From))
                sameFile = true;
            if (Squares.Rank(other.From) == Squares.Rank(move.From))
                sameRank = true;
        }

        if (!rival)
            return "";
        if (!sameFile)
            return FileLetter(move.From);
        if (!sameRank)
            return (Squares.Rank(move.From) + 1).ToString();
        return FileLetter(move.From) + (Squares.Rank(move.From) + 1);
    }

    private static string FileLetter(int square)
    {
        return ((char)('a' + Squares.File(square))).ToString();
    }

    private static char Letter(PieceType type)
    {
        return type switch
        {
            PieceType.Knight => 'N',
            PieceType.Bishop => 'B',
            PieceType.Rook => 'R',
            PieceType.Queen => 'Q',
            PieceType.King => 'K',
            _ => '?'
        };
    }
}
