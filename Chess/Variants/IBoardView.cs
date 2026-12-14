namespace Chess.Variants;

using Engine;

/// <summary>
/// Renders a game as it may be shown to one particular viewer. Open variants
/// return the real position; hidden-information variants redact the squares,
/// castling rights, en passant target, history and results the viewer is not
/// entitled to see. Because every payload is built through this interface
/// (hub pushes and REST alike), the same redaction applies everywhere.
/// </summary>
public interface IBoardView
{
    /// <summary>True when a viewer with no seat sees the real position (open variants).</summary>
    bool RevealsToSpectators { get; }

    /// <summary>True when the viewer may see a square at all.</summary>
    bool IsVisible(GameState state, Color viewer, int square);

    /// <summary>
    /// FEN of the position as the viewer sees it; <paramref name="viewer"/> is
    /// null for spectators, who see the whole board only in open variants.
    /// </summary>
    string RenderFen(GameState state, Color? viewer);

    /// <summary>
    /// En passant target square as the viewer sees it: -1 when masked or when
    /// there is none.
    /// </summary>
    int EnPassant(GameState state, Color? viewer);

    /// <summary>
    /// Move history as the viewer sees it. Hidden-information variants return
    /// only the viewer's own moves, and nothing at all to spectators.
    /// </summary>
    IReadOnlyList<HistoryEntry> History(IReadOnlyList<HistoryEntry> history, Color? viewer);

    /// <summary>
    /// True when a game result (and the reason it ended) may be shown to the
    /// viewer; always true for open variants.
    /// </summary>
    bool RevealsResult(Color? viewer);
}