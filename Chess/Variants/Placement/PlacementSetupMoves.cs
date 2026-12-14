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

    // Takes the piece out of the seat's tray and writes it to an empty square of
    // their own half; the tray is the only source, so a seat can never place a
    // piece it does not own or duplicate one already on the board.
    public static bool TryPlace(GameState state, Color seat, int square, PieceDefinition def)
    {
        if (!InOwnHalf(seat, square) || !state.Board[square].IsEmpty)
            return false;
        var tray = TrayOf(state, seat);
        if (tray == null)
            return false;
        var index = tray.IndexOf(def);
        if (index < 0)
            return false;
        tray.RemoveAt(index);
        state.RecordSet(square, new Piece(seat, def));
        return true;
    }

    // Picks a placed piece back up: the square is cleared and the definition
    // returns to the seat's tray, ready to be placed somewhere else.
    public static bool TryReturn(GameState state, Color seat, int square)
    {
        if (!InOwnHalf(seat, square))
            return false;
        var piece = state.Board[square];
        if (piece.IsEmpty || piece.Color != seat)
            return false;
        var tray = TrayOf(state, seat);
        if (tray == null)
            return false;
        tray.Add(piece.Def!);
        state.RecordSet(square, Piece.Empty);
        return true;
    }

    // The seat's tray, or null when this setup does not deal pieces from one —
    // blind chess shares the setup phase but always plays with a full board.
    public static List<PieceDefinition>? TrayOf(GameState state, Color seat)
    {
        return state.Ext is PlacementState { UsesTray: true } placement
            ? placement.TrayOf(seat)
            : null;
    }
}