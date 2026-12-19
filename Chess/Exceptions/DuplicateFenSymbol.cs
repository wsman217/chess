namespace Chess.Exceptions;

public class DuplicateFenSymbol : Exception
{
    public DuplicateFenSymbol(string message) : base(message)
    {
    }

    public DuplicateFenSymbol(string message, Exception inner) : base(message, inner)
    {
    }
}