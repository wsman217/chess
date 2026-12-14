using Chess.Engine;

namespace Chess.Variants;

public class BlindSetup : IGameSetup
{
    public static BlindSetup Instance { get; } = new();
    
    public void Apply(GameState state, Random rng)
    {
        var standard = Fen.Parse(Fen.StartPosition, state.Pieces);
        state.Castling = CastlingRights.All;
        var placement = new PlacementState { UsesTray = true };
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = standard.Board[square];
            if (!piece.IsEmpty)
                placement.TrayOf(piece.Color).Add(piece.Def!);
        }

        state.Ext = placement;
    }
}