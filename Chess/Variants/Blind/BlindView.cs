using Chess.Engine;

namespace Chess.Variants;

public sealed class BlindView : IBoardView
{
    public static BlindView Instance { get; } = new();

    public bool RevealsToSpectators => false;

    public bool IsVisible(GameState state, Color viewer, int square)
    {
        return true;
    }

    public string RenderFen(GameState state, Color? viewer)
    {
        var enPassant = EnPassant(state, viewer) < 0 ? "-" : null;
        return viewer is not { } seat
            ? Fen.Generate(state, _ => viewer == Color.White ? 'P' : 'p', null, enPassant)
            : Fen.Generate(state, square => Symbol(state, seat, square), null, enPassant);
    }

    public int EnPassant(GameState state, Color? viewer)
    {
        return state.EnPassantSquare;
    }

    public IReadOnlyList<HistoryEntry> History(IReadOnlyList<HistoryEntry> history, Color? viewer)
    {
        if (viewer is not { } seat)
        {
            return new List<HistoryEntry>();
        }
        
        var own = new List<HistoryEntry>(history.Count);
        own.AddRange(history.Where((_, i) => i % 2 == 0 == (seat == Color.White)));

        return own;
    }

    public bool RevealsResult(Color? viewer)
    {
        return true;
    }
    
    private char Symbol(GameState state, Color viewer, int square)
    {
        var piece = state.Board[square];
        if (piece.IsEmpty)
        {
            return '\0';
        }
        
        return !Visibility.IsOwnPiece(state, viewer, square) ? viewer != Color.White ? 'P' : 'p' : Fen.SymbolOf(piece);
    }
}