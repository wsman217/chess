namespace Chess.Variants;

using Engine;

public sealed class NullCaptureEffect : ICaptureEffect
{
    public static NullCaptureEffect Instance { get; } = new();

    public bool Apply(IPositionWriter writer, Move move)
    {
        return false;
    }
}