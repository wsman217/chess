namespace Chess.Engine;

public readonly struct Piece(Color color, PieceDefinition? def) : IEquatable<Piece>
{
    public Color Color { get; } = color;

    public PieceDefinition? Def { get; } = def;
    public bool IsEmpty => Def is null;

    public static readonly Piece Empty = default;

    public static bool operator ==(Piece left, Piece right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Piece left, Piece right)
    {
        return !(left == right);
    }
    
    public bool Equals(Piece other)
    {
        return Color == other.Color && Def == other.Def;
    }
    
    public override bool Equals(object? obj)
    {
        return obj is Piece other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Color, Def);
    }

    public override string ToString()
    {
        return Def is null ? "." : $"{(Color.IsWhite() ? 'w' : 'b')}{Def.FenSymbol}";
    }
}