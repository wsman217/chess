namespace Chess.Engine;

using Variants;

/// <summary>
/// Standard algebraic notation. The move body (piece letter, disambiguation,
/// capture marker, promotion) is derived from the position before the move is
/// applied, so it can reuse the legal list that was just matched; the check and
/// mate suffix needs the position after it. Variant behavior falls out of the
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
        {
            return "";
        }

        if (move.Flags.HasFlag(MoveFlags.Castle))
        {
            return Squares.File(move.To) == 6 ? "O-O" : "O-O-O";
        }

        var piece = before.Board[move.From];
        var capture = move.Flags.HasFlag(MoveFlags.Capture);
        var target = Squares.Name(move.To);

        if (piece.Def?.SanLetter == '\0')
        {
            var body = capture ? $"{(char)('a' + Squares.File(move.From))}x{target}" : target;
            return move.Promotion is not null ? body + "=" + move.Promotion.SanLetter : body;
        }

        var marker = capture ? "x" : "";
        return piece.Def!.SanLetter + Disambiguate(before, move, legalBefore, piece) + marker + target;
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
        {
            return "";
        }
        if (!legality.IsInCheck(after, defender))
        {
            return "";
        }
        return legalReplies().Count == 0 ? "#" : "+";
    }
    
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
            if (other.From == move.From 
                || other.To != move.To 
                || other.IsPlacement 
                || other.Flags.HasFlag(MoveFlags.Castle))
            {
                continue;
            }

            var candidate = before.Board[other.From];
            if (candidate.Def != piece.Def || candidate.Color != piece.Color)
            {
                continue;
            }

            rival = true;
            if (Squares.File(other.From) == Squares.File(move.From))
            {
                sameFile = true;
            }
            if (Squares.Rank(other.From) == Squares.Rank(move.From))
            {
                sameRank = true;
            }
        }

        if (!rival)
        {
            return "";
        }
        if (!sameFile)
        {
            return Squares.FileLetter(move.From);
        }
        if (!sameRank)
        {
            return (Squares.Rank(move.From) + 1).ToString();
        }
        return Squares.FileLetter(move.From) + (Squares.Rank(move.From) + 1);
    }
}