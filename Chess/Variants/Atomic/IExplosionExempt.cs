namespace Chess.Variants.Atomic;

/// <summary>
/// A piece immune to atomic explosions. Declared beside the variant that
/// checks it, so the engine's piece set stays unaware of the rule.
/// </summary>
public interface IExplosionExempt;
