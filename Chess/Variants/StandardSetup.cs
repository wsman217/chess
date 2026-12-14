namespace Chess.Variants;

using Engine;

public sealed class StandardSetup : IGameSetup
{
    public static StandardSetup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        PlaceBackRank(state, Color.White, 0);
        PlaceBackRank(state, Color.Black, 7);
        for (var file = 0; file < 8; file++)
        {
            state.Board.SetPiece(Squares.Make(file, 1), new Piece(Color.White, PieceType.Pawn));
            state.Board.SetPiece(Squares.Make(file, 6), new Piece(Color.Black, PieceType.Pawn));
        }

        state.Castling = CastlingRights.All;
        state.CastlingGeometry = CastlingGeometry.Standard;
    }

    private static void PlaceBackRank(GameState state, Color color, int rank)
    {
        var order = new[]
        {
            PieceType.Rook,
            PieceType.Knight,
            PieceType.Bishop,
            PieceType.Queen,
            PieceType.King,
            PieceType.Bishop,
            PieceType.Knight,
            PieceType.Rook
        };
        for (var file = 0; file < 8; file++)
            state.Board.SetPiece(Squares.Make(file, rank), new Piece(color, order[file]));
    }
}