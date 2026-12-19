namespace Chess.Exceptions;

public class ColorFormatException : FormatException
{
    public ColorFormatException(string message) : base(message)
    {
    }

    public ColorFormatException(string message, Exception inner) : base(message, inner)
    {
    }
}
