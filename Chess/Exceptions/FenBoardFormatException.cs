namespace Chess.Exceptions;

public class FenBoardFormatException : FormatException
{
    public FenBoardFormatException(string message) : base(message)
    {
    }

    public FenBoardFormatException(string message, Exception inner) : base(message, inner)
    {
    }
}
