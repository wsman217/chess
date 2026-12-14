namespace Chess.Engine;

[Flags]
public enum CastlingRights : byte
{
    None = 0,
    WhiteKingSide = 1 << 0,
    WhiteQueenSide = 1 << 1,
    BlackKingSide = 1 << 2,
    BlackQueenSide = 1 << 3,
    White = WhiteKingSide | WhiteQueenSide,
    Black = BlackKingSide | BlackQueenSide,
    All = White | Black
}

public static class CastlingRightsExtensions
{
    public static CastlingRights ForColor(this CastlingRights rights, Color color)
    {
        return color == Color.White ? rights & CastlingRights.White : rights & CastlingRights.Black;
    }

    public static CastlingRights Without(this CastlingRights rights, CastlingRights remove)
    {
        return rights & ~remove;
    }
}