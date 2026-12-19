using Chess.Engine;

namespace Chess.Variants.ThreeCheck;

public sealed class ThreeCheckState : IGameStateExtra
{
    public int WhiteChecks { get; set; }
    public int BlackChecks { get; set; }

    public IGameStateExtra Clone()
    {
        return new ThreeCheckState { WhiteChecks = WhiteChecks, BlackChecks = BlackChecks };
    }
    
    public void OnMoveApplied(GameState state, Move move, IMoveLegality legality)
    {
        if (!legality.IsInCheck(state, state.SideToMove))
        {
            return;
        }
        
        if (state.SideToMove.Opposite().IsWhite())
        {
            WhiteChecks++;
        }
        else
        {
            BlackChecks++;
        }
    }
}