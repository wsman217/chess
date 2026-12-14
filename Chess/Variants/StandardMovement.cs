namespace Chess.Variants;

using Engine;

public sealed class StandardMovement : IPieceMovement
{
    private static readonly int[] KnightOffsets = { 6, 15, 17, 10, -6, -15, -17, -10 };
    private static readonly int[] KingOffsets = { 1, -1, 8, -8, 7, -7, 9, -9 };
    private static readonly int[] DiagonalDirections = { 7, -7, 9, -9 };
    private static readonly int[] StraightDirections = { 1, -1, 8, -8 };
    private static readonly int[] PawnFileDeltas = { -1, 1 };

    private static readonly PieceType[] PromotionOptions =
        { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };

    private static readonly PieceType[] PromotionOptionsWithKing =
        { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight, PieceType.King };

    private readonly bool _allowKingPromotion;
    private readonly bool _allowCastling;
    private readonly Func<Board, int, Color, bool> _attackCheck;

    public StandardMovement(
        bool allowKingPromotion = false,
        bool allowCastling = true,
        Func<Board, int, Color, bool>? attackCheck = null)
    {
        _allowKingPromotion = allowKingPromotion;
        _allowCastling = allowCastling;
        _attackCheck = attackCheck ?? ((board, square, color) => AttackDetector.IsAttacked(board, square, color));
    }

    public void GenerateMoves(GameState state, List<Move> buffer)
    {
        var board = state.Board;
        var side = state.SideToMove;
        for (var square = 0; square < Squares.Count; square++)
        {
            var piece = board[square];
            if (piece.IsEmpty || piece.Color != side)
                continue;
            switch (piece.Type)
            {
                case PieceType.Pawn:
                    GeneratePawnMoves(state, square, buffer);
                    break;
                case PieceType.Knight:
                    GenerateStepMoves(board, square, side, KnightOffsets, 2, buffer);
                    break;
                case PieceType.King:
                    GenerateStepMoves(board, square, side, KingOffsets, 1, buffer);
                    break;
                case PieceType.Bishop:
                    GenerateSliderMoves(board, square, side, DiagonalDirections, buffer);
                    break;
                case PieceType.Rook:
                    GenerateSliderMoves(board, square, side, StraightDirections, buffer);
                    break;
                case PieceType.Queen:
                    GenerateSliderMoves(board, square, side, DiagonalDirections, buffer);
                    GenerateSliderMoves(board, square, side, StraightDirections, buffer);
                    break;
            }
        }

        if (_allowCastling)
            GenerateCastlingMoves(state, buffer);
    }

    private void GeneratePawnMoves(GameState state, int square, List<Move> buffer)
    {
        var board = state.Board;
        var side = state.SideToMove;
        var rank = Squares.Rank(square);
        var file = Squares.File(square);
        var forward = side == Color.White ? 1 : -1;
        var startRank = side == Color.White ? 1 : 6;
        var promotionRank = side == Color.White ? 7 : 0;

        var oneAhead = rank + forward;
        if (oneAhead is < 0 or > 7)
            return;

        var oneSquare = Squares.Make(file, oneAhead);
        if (board[oneSquare].IsEmpty)
        {
            AddPawnMove(buffer, square, oneSquare, oneAhead == promotionRank, MoveFlags.None);
            if (rank == startRank)
            {
                var twoSquare = Squares.Make(file, rank + 2 * forward);
                if (board[twoSquare].IsEmpty)
                    buffer.Add(new Move(square, twoSquare, MoveFlags.DoublePush));
            }
        }

        foreach (var fileDelta in PawnFileDeltas)
        {
            var targetFile = file + fileDelta;
            if (targetFile is < 0 or > 7)
                continue;
            var target = Squares.Make(targetFile, oneAhead);
            var occupant = board[target];
            if (!occupant.IsEmpty && occupant.Color != side)
            {
                AddPawnMove(buffer, square, target, oneAhead == promotionRank, MoveFlags.Capture);
            }
            else if (occupant.IsEmpty && target == state.EnPassantSquare)
            {
                var victimSquare = side == Color.White ? target - 8 : target + 8;
                var victim = board[victimSquare];
                if (!victim.IsEmpty && victim.Color != side && victim.Type == PieceType.Pawn)
                    buffer.Add(new Move(square, target, MoveFlags.Capture | MoveFlags.EnPassant));
            }
        }
    }

    private void AddPawnMove(List<Move> buffer, int from, int to, bool promotes, MoveFlags flags)
    {
        if (!promotes)
        {
            buffer.Add(new Move(from, to, flags));
            return;
        }

        var options = _allowKingPromotion ? PromotionOptionsWithKing : PromotionOptions;
        foreach (var promotionType in options)
            buffer.Add(new Move(from, to, flags | MoveFlags.Promotion, promotionType));
    }

    private static void GenerateStepMoves(
        Board board,
        int square,
        Color side,
        int[] offsets,
        int maxFileDifference,
        List<Move> buffer)
    {
        var file = Squares.File(square);
        foreach (var offset in offsets)
        {
            var target = square + offset;
            if ((uint)target >= Squares.Count)
                continue;
            if (Math.Abs(Squares.File(target) - file) > maxFileDifference)
                continue;
            var occupant = board[target];
            if (occupant.IsEmpty)
                buffer.Add(new Move(square, target));
            else if (occupant.Color != side)
                buffer.Add(new Move(square, target, MoveFlags.Capture));
        }
    }

    private static void GenerateSliderMoves(
        Board board,
        int square,
        Color side,
        int[] directions,
        List<Move> buffer)
    {
        var file = Squares.File(square);
        foreach (var direction in directions)
        {
            var target = square + direction;
            var lastFile = file;
            while ((uint)target < Squares.Count)
            {
                var targetFile = Squares.File(target);
                if (Math.Abs(targetFile - lastFile) > 1)
                    break;
                lastFile = targetFile;
                var occupant = board[target];
                if (occupant.IsEmpty)
                {
                    buffer.Add(new Move(square, target));
                }
                else
                {
                    if (occupant.Color != side)
                        buffer.Add(new Move(square, target, MoveFlags.Capture));
                    break;
                }

                target += direction;
            }
        }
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

        if (board[kingStart].Type != PieceType.King || board[kingStart].Color != side)
            return false;
        if (board[rookStart].Type != PieceType.Rook || board[rookStart].Color != side)
            return false;

        if (!IsSpanClear(board, kingStart, kingDestination, kingStart, rookStart))
            return false;
        if (!IsSpanClear(board, rookStart, rookDestination, kingStart, rookStart))
            return false;

        return IsSpanSafe(board, kingStart, kingDestination, enemy);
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
    private bool IsSpanSafe(Board board, int from, int to, Color enemy)
    {
        var step = to >= from ? 1 : -1;
        for (var square = from;; square += step)
        {
            if (_attackCheck(board, square, enemy))
                return false;
            if (square == to)
                return true;
        }
    }
}