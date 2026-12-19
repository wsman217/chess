namespace Chess.Variants;

using Engine;

/// <summary>Applies variant-specific board changes triggered by a capture.</summary>
public interface ICaptureEffect
{
    /// <summary>
    /// Runs after the capturing piece has been written to the destination square, so the
    /// captured piece (and, in atomic, the capturer itself) can be removed together with any
    /// other pieces the variant destroys. 
    /// </summary>
    /// <returns>
    /// Returns true when pieces beyond the captured one were removed, which the engine
    /// counts as a capture for the fifty-move clock.
    /// </returns>
    bool Apply(IPositionWriter writer, Move move);
}
