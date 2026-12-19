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
    extension(CastlingRights rights)
    {
        public CastlingRights ForColor(Color color)
        {
            return color.IsWhite() ? rights & CastlingRights.White : rights & CastlingRights.Black;
        }

        public CastlingRights AddFlag(CastlingRights flag)
        {
            return rights | flag;
        }

        public CastlingRights RemoveFlag(CastlingRights flag)
        {
            return rights & ~flag;
        }
    }
}
