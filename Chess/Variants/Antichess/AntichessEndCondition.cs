namespace Chess.Variants;

using Engine;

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
            if (!piece.IsEmpty && piece.Color == state.SideToMove)
            {
                hasPieces = true;
                break;
            }
        }

        if (!hasPieces)
            return GameResult.Win(state.SideToMove, GameResultReason.NoPieces);

        var moves = legalMoves();
        if (moves.Count == 0)
            return GameResult.Win(state.SideToMove, GameResultReason.Stalemate);
        if (state.HalfmoveClock >= 100)
            return GameResult.Draw(GameResultReason.FiftyMove);
        return null;
    }
}