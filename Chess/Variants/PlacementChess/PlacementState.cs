using Chess.Engine;

namespace Chess.Variants.PlacementChess;

/// <summary>
/// Extension state shared by setup-phase variants: whether setup has finished,
/// plus — for variants that arrange from a tray — the pieces each seat has not
/// placed yet. The board itself carries everything already placed.
/// </summary>
public sealed class PlacementState : IGameStateExtra
{
    public bool SetupComplete { get; set; }

    public bool UsesTray { get; init; }

    public List<PieceDefinition> WhiteTray { get; } = [];

    public List<PieceDefinition> BlackTray { get; } = [];

    public List<PieceDefinition> TrayOf(Color color)
    {
        return color.IsWhite() ? WhiteTray : BlackTray;
    }

    public IGameStateExtra Clone()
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
