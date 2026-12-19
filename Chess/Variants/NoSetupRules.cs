namespace Chess.Variants;

using Engine;

/// <summary>
/// Setup rules for variants that begin on a full board and never rearrange:
/// no actions, no tray, nothing hidden — the default attached to
/// <see cref="IVariant.SetupRules"/>.
/// </summary>
public sealed class NoSetupRules : ISetupRules
{
    public static NoSetupRules Instance { get; } = new();

    public IReadOnlyList<Move> Generate(GameState state, Color seat) => [];

    public bool TryApply(GameState state, Color seat, Move move) => false;

    public string? NotReadyReason(GameState state, Color seat) => null;

    public IReadOnlyList<PieceDefinition>? Tray(GameState state, Color seat) => null;

    public bool RevealsSquare(Color viewer, int square) => true;

    public void OnSetupComplete(GameState state)
    {
    }
}
