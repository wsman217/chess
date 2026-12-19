namespace Chess.Exceptions;

public class VariantMalformedException : Exception
{
    public VariantMalformedException(string message) : base(message)
    {
    }

    public VariantMalformedException(string message, Exception inner) : base(message, inner)
    {
    }
}