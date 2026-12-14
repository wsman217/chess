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
    /// True when a player must empty their tray — place every piece of their army —
    /// before finishing setup; false when only the king has to be on the board and
    /// pieces may stay in the tray. Ignored by variants whose setup has no tray.
    /// </summary>
    bool RequiresFullPlacement => false;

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