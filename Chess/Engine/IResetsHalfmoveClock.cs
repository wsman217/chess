namespace Chess.Engine;

/// <summary>
/// A piece whose moves reset the halfmove clock regardless of whether they
/// capture — the pawn rule, expressed as a capability so a variant can grant
/// or withhold it without the engine naming piece types.
/// </summary>
public interface IResetsHalfmoveClock;
