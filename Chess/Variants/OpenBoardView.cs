namespace Chess.Variants;

using Engine;

/// <summary>Board view for open variants: real position, full history, full results.</summary>
public sealed class OpenBoardView : IBoardView
{
    public static OpenBoardView Instance { get; } = new();

    public bool RevealsToSpectators => true;

    public bool IsVisible(GameState state, Color viewer, int square)
    {
        return true;
    }

    public string RenderFen(GameState state, Color? viewer)
    {
        return Fen.Generate(state);
    }

    public int EnPassant(GameState state, Color? viewer)
    {
        return state.EnPassantSquare;
    }

    public IReadOnlyList<HistoryEntry> History(IReadOnlyList<HistoryEntry> history, Color? viewer)
    {
        return history;
    }

    public bool RevealsResult(Color? viewer)
    {
        return true;
    }
}