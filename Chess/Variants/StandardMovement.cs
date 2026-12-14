namespace Chess.Variants;

using Engine;

public sealed class StandardMovement : IPieceMovement
{
    private readonly bool _allowCastling;
    private readonly Func<GameState, int, Color, bool> _attackCheck;

    public StandardMovement(
        bool allowCastling = true,
        Func<GameState, int, Color, bool>? attackCheck = null)
    {
        _allowCastling = allowCastling;
        _attackCheck = attackCheck ?? ((state, square, color) => AttackDetector.IsAttacked(state, square, color));
    }

    public void GenerateMoves(GameState state, List<Move> buffer)
    {
        var side = state.SideToMove;
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = state.Board[square];
            if (piece.IsEmpty || piece.Color != side)
                continue;
            piece.Def!.GenerateMoves(state, square, side, buffer);
        }

        if (_allowCastling)
            GenerateCastlingMoves(state, buffer);
    }

    private void GenerateCastlingMoves(GameState state, List<Move> buffer)
    {
        var side = state.SideToMove;
        var rights = state.Castling.ForColor(side);
        if (rights == CastlingRights.None)
            return;

        var kingSideRight = side == Color.White
            ? CastlingRights.WhiteKingSide
            : CastlingRights.BlackKingSide;
        var queenSideRight = side == Color.White
            ? CastlingRights.WhiteQueenSide
            : CastlingRights.BlackQueenSide;

        if (rights.HasFlag(kingSideRight) && CanCastle(state, true))
            buffer.Add(new Move(
                state.CastlingGeometry.KingStart(side),
                state.CastlingGeometry.KingDestination(side, true),
                MoveFlags.Castle));

        if (rights.HasFlag(queenSideRight) && CanCastle(state, false))
            buffer.Add(new Move(
                state.CastlingGeometry.KingStart(side),
                state.CastlingGeometry.KingDestination(side, false),
                MoveFlags.Castle));
    }

    // 960 twist: pieces standing between king and rook are legal as long as they clear the
    // squares the king and rook actually travel, because both vacate their start squares in
    // the same turn. Only the king's path is attack-checked — the rook may pass through or
    // land on attacked squares.
    private bool CanCastle(GameState state, bool kingSide)
    {
        var board = state.Board;
        var geometry = state.CastlingGeometry;
        var side = state.SideToMove;
        var enemy = side.Opposite();
        var kingStart = geometry.KingStart(side);
        var rookStart = geometry.RookStart(side, kingSide);
        var kingDestination = geometry.KingDestination(side, kingSide);
        var rookDestination = geometry.RookDestination(side, kingSide);

        if (board[kingStart].Def is not IRoyal || board[kingStart].Color != side)
            return false;
        if (board[rookStart].Def is not ICastlingPartner || board[rookStart].Color != side)
            return false;

        if (!IsSpanClear(board, kingStart, kingDestination, kingStart, rookStart))
            return false;
        if (!IsSpanClear(board, rookStart, rookDestination, kingStart, rookStart))
            return false;

        return IsSpanSafe(state, kingStart, kingDestination, enemy);
    }

    // The king and rook vacate their start squares as part of the castling move, so those
    // two squares never block the span — this is what lets a rook sitting between the king
    // and its destination (common in Chess960) still castle.
    private static bool IsSpanClear(Board board, int from, int to, int kingStart, int rookStart)
    {
        var step = to >= from ? 1 : -1;
        for (var square = from;; square += step)
        {
            if (square != kingStart && square != rookStart && !board[square].IsEmpty)
                return false;
            if (square == to)
                return true;
        }
    }

    // Walks the king's travel squares and rejects the castling route if any of them is
    // attacked; starting the walk at the king's own square doubles as the "not in check
    // to begin with" test.
    private bool IsSpanSafe(GameState state, int from, int to, Color enemy)
    {
        var step = to >= from ? 1 : -1;
        for (var square = from;; square += step)
        {
            if (_attackCheck(state, square, enemy))
                return false;
            if (square == to)
                return true;
        }
    }
}
