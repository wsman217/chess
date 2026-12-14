namespace Chess.Engine;

public readonly struct Piece : IEquatable<Piece>
{
    public Color Color { get; }

    /// <summary>The kind of piece standing here, or null for an empty square.</summary>
    public PieceDefinition? Def { get; }

    public bool IsEmpty => Def is null;

    public Piece(Color color, PieceDefinition? def)
    {
        Color = color;
        Def = def;
    }

    public static readonly Piece Empty = default;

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
        return Def is null ? "." : $"{(Color == Color.White ? 'w' : 'b')}{Def.FenSymbol}";
    }
}
