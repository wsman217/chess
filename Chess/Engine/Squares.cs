namespace Chess.Engine;

public static class Squares
{
    public const int Count = 64;

    private const int Files = 8;

    public static int File(int square)
    {
        return square % Files;
    }

    public static int Rank(int square)
    {
        return square / Files;
    }
    
    public static int TranslateRank(int square, int ranksToMove)
    {
        return square + ranksToMove * Files;
    }
    
    public static int Make(int file, int rank)
    {
        return rank * Files + file;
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
    
    public static string FileLetter(int square)
    {
        return ((char)('a' + File(square))).ToString();
    }
}