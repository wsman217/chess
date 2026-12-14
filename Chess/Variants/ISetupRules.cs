namespace Chess.Variants;

using Engine;

/// <summary>
/// Governs a variant's setup phase: which arrangement actions each seat may
/// take, which pieces still wait in its tray, what a viewer may see while
/// arranging, and when setup may finish. Attached to <see cref="IVariant"/> so
/// the hub and snapshot drive setup through this contract alone — a new
/// arrangement style only has to implement it.
/// </summary>
public interface ISetupRules
{
    /// <summary>Arrangement actions the seat may take in the current position.</summary>
    IReadOnlyList<Move> Generate(GameState state, Color seat);

    /// <summary>Applies one arrangement action; returns false when the rules reject it.</summary>
    bool TryApply(GameState state, Color seat, Move move);

    /// <summary>Why the seat may not finish setup yet, or null when it is ready to.</summary>
    string? NotReadyReason(GameState state, Color seat);

    /// <summary>The seat's unplaced pieces, or null when this setup deals no tray.</summary>
    IReadOnlyList<PieceDefinition>? Tray(GameState state, Color seat);

    /// <summary>
    /// Whether the viewer may see what actually stands on a square during setup;
    /// false squares are served as the variant's untouched setup position instead.
    /// </summary>
    bool RevealsSquare(Color viewer, int square);

    /// <summary>Called once both seats finish, so state extensions can record completion.</summary>
    void OnSetupComplete(GameState state);
}
