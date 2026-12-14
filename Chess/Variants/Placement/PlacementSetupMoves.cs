namespace Chess.Variants;

using Engine;

public static class PlacementSetupMoves
{
    public static bool InOwnHalf(Color color, int square)
    {
        return color == Color.White ? square < 32 : square >= 32;
    }

    public static List<Move> Generate(GameState state, Color color)
    {
        var moves = new List<Move>();
        for (var from = 0; from < Squares.Count; from++)
        {
            if (!InOwnHalf(color, from))
                continue;
            var piece = state.Board[from];
            if (piece.IsEmpty || piece.Color != color)
                continue;
            for (var to = 0; to < Squares.Count; to++)
            {
                if (to == from || !InOwnHalf(color, to) || !state.Board[to].IsEmpty)
                    continue;
                moves.Add(new Move(from, to));
            }
        }

        return moves;
    }
}