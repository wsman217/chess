namespace Chess.Engine;

// Attacks are detected by walking outward from the target square instead of generating each
// enemy piece's moves, which keeps the per-candidate check test in move simulation cheap.
// Every definition in the position's catalog answers for its own geometry, so a variant's
// pieces are covered here without the detector knowing what they are.
public static class AttackDetector
{
    public static bool IsAttacked(GameState state, int square, Color byColor)
    {
        if (square < 0)
            return false;

        var board = state.Board;
        foreach (var def in state.Pieces.All)
            if (def.AttacksSquare(board, square, byColor))
                return true;
        return false;
    }
}
