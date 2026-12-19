using Chess.Engine;

namespace Chess.Variants.PlacementChess;

/// <summary>
/// Arrangement from a tray: both halves start empty and each seat's army waits
/// in their tray, so nothing has to be shuffled aside to free a square. The
/// pieces are the standard starting army, parsed once at setup time.
/// </summary>
public sealed class PlacementSetup : IGameSetup
{
    public static PlacementSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        var standard = Fen.Parse(Fen.StandardPosition, state.Pieces);
        state.Castling = CastlingRights.None;
        var placement = new PlacementState { UsesTray = true };
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = standard.Board[square];
            if (!piece.IsEmpty)
            {
                placement.TrayOf(piece.Color).Add(piece.Def!);
            }
        }

        state.ExtraState = placement;
    }
}
