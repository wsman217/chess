namespace Chess.Variants;

using Engine;

/// <summary>The atomic pawn: standard movement, immune to the blast.</summary>
public sealed class AtomicPawnDefinition : PawnDefinition, IExplosionExempt
{
    public AtomicPawnDefinition(IReadOnlyList<PieceDefinition> targets)
        : base(targets)
    {
    }
}
