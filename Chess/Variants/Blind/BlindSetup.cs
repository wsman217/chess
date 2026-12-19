using Chess.Engine;
using Chess.Variants.PlacementChess;

namespace Chess.Variants.Blind;

public class BlindSetup : IGameSetup
{
    public static BlindSetup Instance { get; } = new();

    // TODO add setup for CastlingGeometry. Fen.Parse should do this is we just manage to provide the FEN castling state with the Shredder style FEN.
    public void Apply(GameState state, Random rng)
    {
        var standard = Fen.Parse(Fen.StandardPosition, state.Pieces);
        state.Castling = CastlingRights.All;
        var placement = new PlacementState { UsesTray = true };
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = standard.Board[square];
            if (!piece.IsEmpty)
                placement.TrayOf(piece.Color).Add(piece.Def!);
        }

        state.ExtraState = placement;
    }
}
