namespace Chess.Engine;

[Flags]
public enum MoveFlags : byte
{
    None = 0,
    Capture = 1 << 0,
    DoublePush = 1 << 1,
    EnPassant = 1 << 2,
    Castle = 1 << 3,
    Promotion = 1 << 4,
    Placement = 1 << 5
}

public readonly struct Move(int from, int to, MoveFlags flags = MoveFlags.None, PieceDefinition? promotion = null)
    : IEquatable<Move>
{
    public int From { get; } = from;
    public int To { get; } = to;

    public PieceDefinition? Promotion { get; } = promotion;

    public MoveFlags Flags { get; } = flags;

    public static readonly Move None = new(-1, -1);

    public bool IsCapture => (Flags & MoveFlags.Capture) != 0;

    public bool IsPlacement => (Flags & MoveFlags.Placement) != 0;

    public bool SameAction(Move other)
    {
        return From == other.From && To == other.To && Promotion == other.Promotion;
    }

    public static bool operator ==(Move left, Move right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Move left, Move right)
    {
        return !(left == right);
    }
    
    public bool Equals(Move other)
    {
        return From == other.From &&
               To == other.To &&
               Promotion == other.Promotion &&
               Flags == other.Flags;
    }

    public override bool Equals(object? obj)
    {
        return obj is Move other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(From, To, Promotion, Flags);
    }

    public override string ToString()
    {
        if (IsPlacement)
        {
            return $"= {Squares.Name(To)}{PromotionSuffix(Promotion)}";
        }

        var text = Flags.HasFlag(MoveFlags.Castle)
            ? To == Squares.Make(6, Squares.Rank(From)) ? "O-O" : "O-O-O"
            : $"{Squares.Name(From)}{(IsCapture ? "x" : "")}{Squares.Name(To)}";
        return text + PromotionSuffix(Promotion);
    }

    private static string PromotionSuffix(PieceDefinition? promotion)
    {
        return promotion is null ? "" : $"={promotion.SanLetter}";
    }
}