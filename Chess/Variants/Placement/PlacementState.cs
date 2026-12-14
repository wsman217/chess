namespace Chess.Variants;

using Engine;

/// <summary>
/// Extension state shared by setup-phase variants: whether setup has finished,
/// plus — for variants that arrange from a tray — the pieces each seat has not
/// placed yet. The board itself carries everything already placed.
/// </summary>
public sealed class PlacementState : IGameStateExt
{
    public bool SetupComplete { get; set; }

    /// <summary>True when this setup deals pieces from a tray rather than starting full.</summary>
    public bool UsesTray { get; set; }

    public List<PieceDefinition> WhiteTray { get; } = [];

    public List<PieceDefinition> BlackTray { get; } = [];

    public List<PieceDefinition> TrayOf(Color color)
    {
        return color == Color.White ? WhiteTray : BlackTray;
    }

    public IGameStateExt Clone()
    {
        var clone = new PlacementState { SetupComplete = SetupComplete, UsesTray = UsesTray };
        clone.WhiteTray.AddRange(WhiteTray);
        clone.BlackTray.AddRange(BlackTray);
        return clone;
    }

    public void OnMoveApplied(GameState state, Move move, IMoveLegality legality)
    {
    }
}
