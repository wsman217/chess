namespace Chess.Engine;

/// <summary>
/// One kind of piece: its notation (FEN symbol, SAN letter) and both directions
/// of its movement — forward generation for move lists, and the reverse "does a
/// piece of this kind attack that square" query that powers check detection,
/// castling safety and vision. Variants add pieces by subclassing and
/// registering the instances in their <see cref="PieceCatalog"/>, which keeps
/// generation and attack detection reading the same geometry by construction.
/// </summary>
public abstract class PieceDefinition
{
    /// <summary>Lowercase letter used for this piece in FEN positions (e.g. <c>'n'</c>).</summary>
    public abstract char FenSymbol { get; }

    /// <summary>
    /// Letter used for this piece in algebraic notation (e.g. <c>'N'</c>).
    /// <c>'\0'</c> means the piece writes no letter.
    /// </summary>
    public abstract char SanLetter { get; }

    /// <summary>
    /// Appends every pseudo-legal move this piece can make from
    /// <paramref name="from"/> for <paramref name="color"/>.
    /// </summary>
    public abstract void GenerateMoves(GameState state, int from, Color color, List<Move> buffer);

    /// <summary>
    /// True when a piece of this definition attacks <paramref name="target"/>,
    /// walked outward from the target — the inverse of <see cref="GenerateMoves"/>.
    /// </summary>
    public abstract bool AttacksSquare(Board board, int target, Color byColor);

    /// <summary>
    /// Appends one-square moves to every offset, rejecting targets off the board
    /// or across a file wrap; an enemy occupant is reachable as a capture.
    /// <paramref name="maxFileDifference"/> bounds how far one-step may cross files,
    /// which is what keeps edge-adjacent offsets from wrapping to the far side.
    /// </summary>
    protected static void GenerateSteps(
        Board board,
        int square,
        Color side,
        int[] offsets,
        int maxFileDifference,
        List<Move> buffer)
    {
        var file = Squares.File(square);
        foreach (var offset in offsets)
        {
            var target = square + offset;
            if ((uint)target >= Squares.Count)
            {
                continue;
            }
            if (Math.Abs(Squares.File(target) - file) > maxFileDifference)
            {
                continue;
            }
            var occupant = board[target];
            if (occupant.IsEmpty)
            {
                buffer.Add(new Move(square, target));
            }
            else if (occupant.Color != side)
            {
                buffer.Add(new Move(square, target, MoveFlags.Capture));
            }
        }
    }

    /// <summary>
    /// Appends moves along each direction until the board edge, a file wrap or an
    /// occupied square stops the ray; an enemy occupant is reachable as a capture.
    /// <paramref name="maxDistance"/> caps how many squares one move may travel.
    /// </summary>
    protected static void GenerateSlide(
        Board board,
        int square,
        Color side,
        int[] directions,
        List<Move> buffer,
        int maxDistance = int.MaxValue)
    {
        var file = Squares.File(square);
        foreach (var direction in directions)
        {
            var target = square + direction;
            var lastFile = file;
            var distance = 0;
            while ((uint)target < Squares.Count)
            {
                var targetFile = Squares.File(target);
                if (Math.Abs(targetFile - lastFile) > 1)
                {
                    break;
                }
                lastFile = targetFile;
                var occupant = board[target];
                if (occupant.IsEmpty)
                {
                    buffer.Add(new Move(square, target));
                }
                else
                {
                    if (occupant.Color != side)
                    {
                        buffer.Add(new Move(square, target, MoveFlags.Capture));
                    }
                    break;
                }

                if (++distance >= maxDistance)
                {
                    break;
                }
                target += direction;
            }
        }
    }

    /// <summary>
    /// True when a piece of this definition stands on one of the offsets from
    /// <paramref name="target"/> — the step query walked backwards from the
    /// square being tested.
    /// </summary>
    protected bool StepsAttack(Board board, int target, Color attackerColor, int[] offsets, int maxFileDifference)
    {
        var file = Squares.File(target);
        return (from offset in offsets
            select target + offset
            into @from
            where (uint)@from < Squares.Count
            where Math.Abs(Squares.File(@from) - file) <= maxFileDifference
            select board[@from]).Any(attacker => attacker.Def == this && attacker.Color == attackerColor);
    }

    /// <summary>
    /// True when a piece of this definition slides onto <paramref name="target"/>
    /// along one of the directions with every intervening square empty; the ray
    /// stops at the first occupant either way.
    /// </summary>
    protected bool SlideAttacks(
        Board board,
        int target,
        Color byColor,
        int[] directions,
        int maxDistance = int.MaxValue)
    {
        foreach (var direction in directions)
        {
            var from = target + direction;
            var lastFile = Squares.File(target);
            var distance = 0;
            while ((uint)from < Squares.Count)
            {
                var file = Squares.File(from);
                if (Math.Abs(file - lastFile) > 1)
                {
                    break;
                }
                lastFile = file;
                var occupant = board[from];
                if (!occupant.IsEmpty)
                {
                    if (occupant.Def == this && occupant.Color == byColor)
                    {
                        return true;
                    }
                    break;
                }

                if (++distance >= maxDistance)
                {
                    break;
                }
                from += direction;
            }
        }

        return false;
    }
    
    public string PromotionName()
    {
        return FenSymbol.ToString();
    }
}