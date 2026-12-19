using Chess.Engine;

namespace Chess.Variants.Antichess;

public sealed class AntichessEndCondition : IEndCondition
{
    public GameResult? Evaluate(
        GameState state,
        Move lastMove,
        IMoveLegality legality,
        Func<IReadOnlyList<Move>> legalMoves)
    {
        var hasPieces = false;
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = state.Board[square];
            if (piece.IsEmpty || piece.Color != state.SideToMove)
            {
                continue;
            }
            hasPieces = true;
            break;
        }

        if (!hasPieces)
        {
            return GameResult.Win(state.SideToMove, GameResultReason.NoPieces);
        }

        var moves = legalMoves();
        if (moves.Count == 0)
        {
            return GameResult.Win(state.SideToMove, GameResultReason.Stalemate);
        }

        return state.HalfMoveClock >= 100 ? GameResult.Draw(GameResultReason.FiftyMove) : null;
    }
}
