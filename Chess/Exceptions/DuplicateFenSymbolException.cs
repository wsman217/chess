namespace Chess.Exceptions;

public class DuplicateFenSymbolException : ArgumentException
{
    public DuplicateFenSymbolException(string message) : base(message)
    {
    }

    public DuplicateFenSymbolException(string message, Exception inner) : base(message, inner)
    {
    }
}
