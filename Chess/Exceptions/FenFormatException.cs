namespace Chess.Exceptions;

public class FenFormatException : FormatException
{
    public FenFormatException(string message) : base(message)
    {
    }

    public FenFormatException(string message, Exception inner) : base(message, inner)
    {
    }
}
