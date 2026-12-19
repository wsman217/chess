namespace Chess.Engine.Pieces;

/// <summary>The pawn: forward advance, diagonal capture, en passant, and promotion.</summary>
public class PawnDefinition : PieceDefinition, IPromotable, IResetsHalfMoveClock
{
    private static readonly int[] FileDeltas = [-1, 1];

    /// <inheritdoc />
    public override char FenSymbol => 'p';

    /// <inheritdoc />
    public override char SanLetter => '\0';

    /// <inheritdoc />
    public IReadOnlyList<PieceDefinition> Targets { get; }

    /// <param name="targets">The pieces this pawn may promote into, chosen by the variant that registers it.</param>
    public PawnDefinition(IReadOnlyList<PieceDefinition> targets)
    {
        Targets = targets;
    }

    /// <inheritdoc />
    public override void GenerateMoves(GameState state, int from, Color color, List<Move> buffer)
    {
        var board = state.Board;
        var rank = Squares.Rank(from);
        var file = Squares.File(from);
        var forward = color.IsWhite() ? 1 : -1;
        var startRank = color.IsWhite() ? 1 : 6;
        var promotionRank = color.IsWhite() ? 7 : 0;

        var oneAhead = rank + forward;
        if (oneAhead is < 0 or > 7)
        {
            return;
        }

        var oneSquare = Squares.Make(file, oneAhead);
        if (board[oneSquare].IsEmpty)
        {
            AddPawnMove(buffer, from, oneSquare, oneAhead == promotionRank, MoveFlags.None);
            if (rank == startRank)
            {
                var twoSquare = Squares.Make(file, rank + 2 * forward);
                if (board[twoSquare].IsEmpty)
                {
                    buffer.Add(new Move(from, twoSquare, MoveFlags.DoublePush));
                }
            }
        }

        foreach (var fileDelta in FileDeltas)
        {
            var targetFile = file + fileDelta;
            if (targetFile is < 0 or > 7)
            {
                continue;
            }

            var target = Squares.Make(targetFile, oneAhead);
            var occupant = board[target];
            switch (occupant.IsEmpty)
            {
                case true when target == state.EnPassantSquare:
                {
                    var victimSquare = Squares.Make(targetFile, rank);
                    var victim = board[victimSquare];
                    if (!victim.IsEmpty && victim.Color != color && victim.Def == this)
                    {
                        buffer.Add(new Move(from, target, MoveFlags.Capture | MoveFlags.EnPassant));
                    }

                    break;
                }
                case false when occupant.Color != color:
                {
                    AddPawnMove(buffer, from, target, oneAhead == promotionRank, MoveFlags.Capture);
                    break;
                }
            }
        }
    }

    /// <inheritdoc />
    public override bool AttacksSquare(Board board, int target, Color byColor)
    {
        var rank = Squares.Rank(target);
        var attackerRank = byColor.IsWhite() ? rank - 1 : rank + 1;
        if (attackerRank is < 0 or > 7)
            return false;

        var file = Squares.File(target);
        foreach (var fileDelta in FileDeltas)
        {
            var attackerFile = file + fileDelta;
            if (attackerFile is < 0 or > 7)
                continue;
            var attacker = board[Squares.Make(attackerFile, attackerRank)];
            if (attacker.Def == this && attacker.Color == byColor)
                return true;
        }

        return false;
    }

    private void AddPawnMove(List<Move> buffer, int from, int to, bool promotes, MoveFlags flags)
    {
        if (!promotes)
        {
            buffer.Add(new Move(from, to, flags));
            return;
        }

        foreach (var target in Targets)
        {
            buffer.Add(new Move(from, to, flags | MoveFlags.Promotion, target));
        }
    }
}
