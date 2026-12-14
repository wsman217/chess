namespace Chess.Engine;

public static class Squares
{
    public const int Count = 64;

    public static int File(int square)
    {
        return square & 7;
    }

    public static int Rank(int square)
    {
        return square >> 3;
    }

    public static int Make(int file, int rank)
    {
        return rank * 8 + file;
    }

    public static bool IsValid(int square)
    {
        return (uint)square < Count;
    }

    public static string Name(int square)
    {
        return $"{(char)('a' + File(square))}{Rank(square) + 1}";
    }

    public static int FromName(string name)
    {
        var file = char.ToLowerInvariant(name[0]) - 'a';
        var rank = name[1] - '1';
        return Make(file, rank);
    }
}