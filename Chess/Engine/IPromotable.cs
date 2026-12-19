namespace Chess.Engine;

/// <summary>
/// A piece that can promote. <see cref="Targets"/> lists the definitions it may
/// promote into, configured per variant — a variant decides here whether a
/// pawn may become a king or a superqueen.
/// </summary>
public interface IPromotable
{
    /// <summary>The pieces this piece may become when it reaches the far rank.</summary>
    IReadOnlyList<PieceDefinition> Targets { get; }
}
