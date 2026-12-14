namespace Chess.Engine;

public readonly struct Piece : IEquatable<Piece>
{
    public Color Color { get; }
    public PieceType Type { get; }

    public bool IsEmpty => Type == PieceType.None;

    public Piece(Color color, PieceType type)
    {
        Color = color;
        Type = type;
    }

    public static readonly Piece Empty = default;

    public bool Equals(Piece other)
    {
        return Color == other.Color && Type == other.Type;
    }

    public override bool Equals(object? obj)
    {
        return obj is Piece other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((int)Color << 3) | (int)Type;
    }

    public override string ToString()
    {
        return Type == PieceType.None ? "." : $"{(Color == Color.White ? 'w' : 'b')}{Type}";
    }
}