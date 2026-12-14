namespace Chess.Variants;

using Engine;

/// <summary>Decides which moves and positions are legal for a variant.</summary>
public interface IMoveLegality
{
    /// <summary>
    /// True when <paramref name="color"/>'s king is currently attacked.
    /// Variants without royal kings (antichess) always return false.
    /// </summary>
    bool IsInCheck(GameState state, Color color);

    /// <summary>
    /// Called after a candidate move has been applied to the state, with <paramref name="mover"/>
    /// being the player who made the move. Returns false to discard the move, e.g. because it
    /// left the mover's own king attacked. The engine rolls the move back when this returns false.
    /// </summary>
    bool IsLegalAfterMove(GameState state, Color mover);

    /// <summary>
    /// Removes moves from the pseudo-legal list before any of them are simulated, letting a
    /// variant enforce a rule cheaply for the whole list — for example antichess drops every
    /// non-capture whenever a capture exists.
    /// </summary>
    void PreFilter(GameState state, List<Move> moves);
}