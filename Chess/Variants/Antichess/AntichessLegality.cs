namespace Chess.Variants;

using Engine;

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

    // Captures are compulsory in antichess: as soon as the list contains one capture,
    // every non-capture is dropped, forcing the player to take material.
    public void PreFilter(GameState state, List<Move> moves)
    {
        var hasCapture = false;
        foreach (var move in moves)
            if ((move.Flags & MoveFlags.Capture) != 0)
            {
                hasCapture = true;
                break;
            }

        if (!hasCapture)
            return;
        moves.RemoveAll(move => (move.Flags & MoveFlags.Capture) == 0);
    }
}