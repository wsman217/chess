using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Atomic;

/// <summary>The atomic pawn: standard movement, immune to the blast.</summary>
public sealed class AtomicPawnDefinition(IReadOnlyList<PieceDefinition> targets)
    : PawnDefinition(targets), IExplosionExempt;
