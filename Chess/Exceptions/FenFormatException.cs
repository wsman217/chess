namespace Chess.Exceptions;

public class FenFormatException : Exception
{
    public FenFormatException(string message) : base(message)
    {
    }

    public FenFormatException(string message, Exception inner) : base(message, inner)
    {
    }
}