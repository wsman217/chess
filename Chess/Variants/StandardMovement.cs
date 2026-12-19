namespace Chess.Variants;

using Engine;

public sealed class StandardMovement(
    bool allowCastling = true,
    Func<GameState, int, Color, bool>? attackCheck = null)
    : IPieceMovement
{
    private readonly Func<GameState, int, Color, bool> _attackCheck = attackCheck ?? AttackDetector.IsAttacked;

    public void GenerateMoves(GameState state, List<Move> buffer)
    {
        var side = state.SideToMove;
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = state.Board[square];
            if (piece.IsEmpty || piece.Color != side)
            {
                continue;
            }
            piece.Def!.GenerateMoves(state, square, side, buffer);
        }

        if (allowCastling)
        {
            GenerateCastlingMoves(state, buffer);
        }
    }

    private void GenerateCastlingMoves(GameState state, List<Move> buffer)
    {
        var side = state.SideToMove;
        var rights = state.Castling.ForColor(side);
        if (rights == CastlingRights.None)
        {
            return;
        }

        var kingSideRight = side.IsWhite()
            ? CastlingRights.WhiteKingSide
            : CastlingRights.BlackKingSide;
        var queenSideRight = side.IsWhite()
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
    
    private bool CanCastle(GameState state, bool kingSide)
    {
        var board = state.Board;
        var geometry = state.CastlingGeometry;
        var side = state.SideToMove;
        var enemy = side.Opposite();
        var kingStart = geometry.KingStart(side);
        var rookStart = geometry.RookStart(side, kingSide);
        var kingDestination = state.CastlingGeometry.KingDestination(side, kingSide);
        var rookDestination = state.CastlingGeometry.RookDestination(side, kingSide);

        if (board[kingStart].Def is not IRoyal || board[kingStart].Color != side)
        {
            return false;
        }
        if (board[rookStart].Def is not ICastlingPartner || board[rookStart].Color != side)
        {
            return false;
        }

        if (!IsSpanClear(board, kingStart, kingDestination, kingStart, rookStart))
        {
            return false;
        }
        if (!IsSpanClear(board, rookStart, rookDestination, kingStart, rookStart))
        {
            return false;
        }

        return IsSpanSafe(state, kingStart, kingDestination, enemy);
    }
    
    private static bool IsSpanClear(Board board, int from, int to, int kingStart, int rookStart)
    {
        var step = to >= from ? 1 : -1;
        for (var square = from;; square += step)
        {
            if (square != kingStart && square != rookStart && !board[square].IsEmpty)
            {
                return false;
            }
            if (square == to)
            {
                return true;
            }
        }
    }
    
    private bool IsSpanSafe(GameState state, int from, int to, Color enemy)
    {
        var step = to >= from ? 1 : -1;
        for (var square = from;; square += step)
        {
            if (_attackCheck(state, square, enemy))
            {
                return false;
            }
            if (square == to)
            {
                return true;
            }
        }
    }
}