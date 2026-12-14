namespace Chess.Variants;

using Engine;

public sealed class ThreeCheckState : IGameStateExt
{
    public int WhiteChecks { get; set; }
    public int BlackChecks { get; set; }

    public IGameStateExt Clone()
    {
        return new ThreeCheckState { WhiteChecks = WhiteChecks, BlackChecks = BlackChecks };
    }

    // Runs after the side to move has flipped, so the player who just moved is the opposite
    // color; a move that leaves the opponent in check therefore credits the mover.
    public void OnMoveApplied(GameState state, Move move, IMoveLegality legality)
    {
        if (!legality.IsInCheck(state, state.SideToMove))
            return;
        if (state.SideToMove.Opposite() == Color.White)
            WhiteChecks++;
        else
            BlackChecks++;
    }
}