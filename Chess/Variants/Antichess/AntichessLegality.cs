using Chess.Engine;

namespace Chess.Variants.Antichess;

public sealed class AntichessLegality : IMoveLegality
{
    public bool IsInCheck(GameState state, Color color)
    {
        return false;
    }

    public bool IsLegalAfterMove(GameState state, Color mover)
    {
        return true;
    }

    public void PreFilter(GameState state, List<Move> moves)
    {
        if (moves.Any(move => move.IsCapture))
        {
            moves.RemoveAll(move => !move.IsCapture);
        }
    }
}
