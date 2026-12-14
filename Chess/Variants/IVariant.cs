namespace Chess.Variants;

using Engine;

/// <summary>
/// Describes one playable chess variant: how the game starts, how pieces move,
/// which moves are legal, how captures resolve, and when the game ends.
/// </summary>
public interface IVariant
{
    /// <summary>Stable identifier used by the API and room links (e.g. "standard").</summary>
    string Id { get; }

    /// <summary>Display name shown in the lobby.</summary>
    string Name { get; }

    /// <summary>One-line description shown next to the name in the lobby.</summary>
    string Description { get; }

    /// <summary>
    /// True when players arrange their pieces before play begins; the hub then enters
    /// the setup phase instead of starting the game as soon as both players join.
    /// </summary>
    bool RequiresSetup { get; }

    /// <summary>
    /// Rules for the setup phase — how each seat arranges its army, what its
    /// tray holds, what a viewer may see while arranging, and when setup may
    /// finish. Variants that never rearrange keep the default no-op rules.
    /// </summary>
    ISetupRules SetupRules => NoSetupRules.Instance;

    /// <summary>Builds the initial position when a game is created.</summary>
    IGameSetup Setup { get; }

    /// <summary>The piece definitions this variant plays with — its board's alphabet.</summary>
    PieceCatalog Pieces { get; }

    /// <summary>Generates piece movement; shared by every variant that uses standard movement rules.</summary>
    IPieceMovement Movement { get; }

    /// <summary>Defines check rules and filters out illegal moves (e.g. compulsory captures in antichess).</summary>
    IMoveLegality Legality { get; }

    /// <summary>Extra board mutation applied when a capture resolves (e.g. explosions in atomic).</summary>
    ICaptureEffect CaptureEffect { get; }

    /// <summary>Inspects the position after each move to decide the result, or null if play continues.</summary>
    IEndCondition EndCondition { get; }

    /// <summary>Takes over move generation for special phases (e.g. the placement setup phase).</summary>
    IGamePhase Phase { get; }

    /// <summary>
    /// How the position is rendered for each viewer. Open variants use
    /// <see cref="OpenBoardView"/>; hidden-information variants mask the squares
    /// and history the viewer may not see.
    /// </summary>
    IBoardView BoardView => OpenBoardView.Instance;
}