using Chess.Engine;
using Chess.Engine.Pieces;

namespace Chess.Variants.Chess960;

public sealed class Chess960Setup : IGameSetup
{
    public static Chess960Setup Instance { get; } = new();

    public void Apply(GameState state, Random rng)
    {
        var backRank = GenerateBackRank(rng);
        var kingFile = 0;
        var rookFiles = new List<int>();
        for (var file = 0; file < 8; file++)
        {
            var def = backRank[file];
            state.Board.SetPiece(Squares.Make(file, 0), new Piece(Color.White, def));
            state.Board.SetPiece(Squares.Make(file, 7), new Piece(Color.Black, def));
            switch (def)
            {
                case IRoyal:
                    kingFile = file;
                    break;
                case ICastlingPartner:
                    rookFiles.Add(file);
                    break;
            }
        }

        for (var file = 0; file < 8; file++)
        {
            state.Board.SetPiece(Squares.Make(file, 1), new Piece(Color.White, StandardPieces.Pawn));
            state.Board.SetPiece(Squares.Make(file, 6), new Piece(Color.Black, StandardPieces.Pawn));
        }

        var rookLeft = Math.Min(rookFiles[0], rookFiles[1]);
        var rookRight = Math.Max(rookFiles[0], rookFiles[1]);
        state.Castling = CastlingRights.All;
        state.CastlingGeometry = new CastlingGeometry(
            Squares.Make(kingFile, 0),
            Squares.Make(kingFile, 7),
            Squares.Make(rookRight, 0),
            Squares.Make(rookLeft, 0),
            Squares.Make(rookRight, 7),
            Squares.Make(rookLeft, 7));
    }

    private static PieceDefinition[] GenerateBackRank(Random rng)
    {
        var backRank = new PieceDefinition[8];
        List<int> remaining = [0, 1, 2, 3, 4, 5, 6, 7];
        List<int> evenSquares = [0, 2, 4, 6];
        List<int> oddSquares = [1, 3, 5, 7];
        
        var firstBishop = evenSquares[rng.Next(evenSquares.Count)];
        var secondBishop = oddSquares[rng.Next(oddSquares.Count)];
        
        backRank[firstBishop] = StandardPieces.Bishop;
        backRank[secondBishop] = StandardPieces.Bishop;
        remaining.Remove(firstBishop);
        remaining.Remove(secondBishop);

        var queenSquare = remaining[rng.Next(remaining.Count)];
        backRank[queenSquare] = StandardPieces.Queen;
        remaining.Remove(queenSquare);

        var knights = PickTwo(rng, remaining);
        foreach (var knight in knights)
        {
            backRank[knight] = StandardPieces.Knight;
            remaining.Remove(knight);
        }

        remaining.Sort();
        backRank[remaining[0]] = StandardPieces.Rook;
        backRank[remaining[1]] = StandardPieces.King;
        backRank[remaining[2]] = StandardPieces.Rook;
        return backRank;
    }

    private static List<int> PickTwo(Random rng, List<int> values)
    {
        var first = rng.Next(values.Count);
        var second = rng.Next(values.Count - 1);
        if (second >= first)
        {
            second++;
        }
        return [values[first], values[second]];
    }
}