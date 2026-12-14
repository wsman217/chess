namespace Chess.Engine;

using Variants;

// Moves are applied and undone through a journal-based make/unmake pair (BeginMove and
// RollbackMove). Applying writes the square changes, runs the variant's capture effect,
// refreshes derived state and flips the side to move; rolling back replays the journal in
// reverse. Legal move generation simulates every pseudo-legal candidate this way, so the
// real position is never disturbed by the search.
public sealed class GameEngine : IPositionWriter
{
    private readonly List<Move> _pseudoMoves = new();
    private readonly List<Move> _legalMoves = new();
    private readonly List<UndoRecord> _undoStack = new();
    private readonly List<Move>[] _perftPseudo;
    private readonly List<Move>[] _perftLegal;
    private readonly Func<IReadOnlyList<Move>> _legalMovesSource;
    private Move _lastMove = Move.None;

    public IVariant Variant { get; }
    public GameState State { get; }

    public GameEngine(IVariant variant, GameState state)
    {
        Variant = variant;
        State = state;
        _perftPseudo = new List<Move>[64];
        _perftLegal = new List<Move>[64];
        for (var i = 0; i < 64; i++)
        {
            _perftPseudo[i] = new List<Move>();
            _perftLegal[i] = new List<Move>();
        }

        _legalMovesSource = GetLegalMoves;
    }

    public static GameEngine Create(IVariant variant, Random? rng = null)
    {
        var state = new GameState(variant.Pieces);
        variant.Setup.Apply(state, rng ?? Random.Shared);
        return new GameEngine(variant, state);
    }

    GameState IPositionWriter.State => State;

    public void SetPiece(int square, Piece piece)
    {
        State.RecordSet(square, piece);
    }

    public bool IsInCheck(Color color)
    {
        return Variant.Legality.IsInCheck(State, color);
    }

    public IReadOnlyList<Move> GetLegalMoves()
    {
        return new List<Move>(GenerateLegalMoves(_pseudoMoves, _legalMoves));
    }

    private List<Move> GenerateLegalMoves(List<Move> pseudo, List<Move> legal)
    {
        pseudo.Clear();
        legal.Clear();
        if (!Variant.Phase.TryGenerateMoves(State, pseudo))
            Variant.Movement.GenerateMoves(State, pseudo);
        Variant.Legality.PreFilter(State, pseudo);

        // Each candidate is applied and immediately undone; only moves that leave the
        // mover in a legal position (e.g. not in check) survive the filter.
        foreach (var move in pseudo)
        {
            var record = BeginMove(move);
            var mover = State.SideToMove.Opposite();
            if (Variant.Legality.IsLegalAfterMove(State, mover))
                legal.Add(move);
            RollbackMove(record);
        }

        return legal;
    }

    public bool TryMakeMove(Move move)
    {
        return TryMakeMove(move, out _);
    }

    public bool TryMakeMove(Move move, out Move applied)
    {
        return TryMakeMove(move, out applied, out _);
    }

    // The matched move's notation is built from the pre-move position and the
    // same legal list the match came from, which is what makes disambiguation
    // available for free; the suffix is appended once the move is on the board.
    public bool TryMakeMove(Move move, out Move applied, out string san)
    {
        applied = Move.None;
        san = "";
        var legal = GetLegalMoves();

        for (var i = 0; i < legal.Count; i++)
        {
            if (!legal[i].SameAction(move))
                continue;
            applied = legal[i];
            san = San.Generate(State, applied, legal);
            ApplyMove(applied);
            san += San.Suffix(
                State,
                Variant.Legality,
                () => GenerateLegalMoves(_pseudoMoves, _legalMoves));
            return true;
        }

        return false;
    }

    public void ApplyMove(Move move)
    {
        var record = BeginMove(move);
        _undoStack.Add(record);
        _lastMove = move;
    }

    public void UnmakeMove()
    {
        var lastIndex = _undoStack.Count - 1;
        var record = _undoStack[lastIndex];
        _undoStack.RemoveAt(lastIndex);
        RollbackMove(record);
        _lastMove = _undoStack.Count > 0 ? _undoStack[^1].Move : Move.None;
    }

    public GameResult? GetResult()
    {
        return Variant.EndCondition.Evaluate(State, _lastMove, Variant.Legality, _legalMovesSource);
    }

    public long Perft(int depth)
    {
        return Perft(depth, 0);
    }

    // Walks the full legal move tree to a given depth; used by the perft tests to validate
    // move generation against published node counts.
    private long Perft(int depth, int level)
    {
        if (depth <= 0)
            return 1;
        var legal = GenerateLegalMoves(_perftPseudo[level], _perftLegal[level]);
        if (depth == 1)
            return legal.Count;
        long nodes = 0;
        foreach (var move in legal)
        {
            ApplyMove(move);
            nodes += Perft(depth - 1, level + 1);
            UnmakeMove();
        }

        return nodes;
    }

    // Core make step: applies the move to the board, runs the variant's capture effect,
    // re-derives castling rights and turn counters, flips the side to move and notifies the
    // extension state. The returned record plus the change journal are the only way back.
    private UndoRecord BeginMove(Move move)
    {
        var record = new UndoRecord
        {
            Move = move,
            PreviousCastling = State.Castling,
            PreviousEnPassant = State.EnPassantSquare,
            PreviousHalfmoveClock = State.HalfmoveClock,
            PreviousFullmoveNumber = State.FullmoveNumber,
            PreviousExt = State.Ext,
            PreviousWhiteKing = State.Board.CachedKingSquare(Color.White),
            PreviousBlackKing = State.Board.CachedKingSquare(Color.Black),
            ChangeOffset = State.BeginChanges()
        };
        if (State.Ext != null)
            State.Ext = State.Ext.Clone();

        var movingPiece = move.IsPlacement
            ? new Piece(State.SideToMove, move.Promotion)
            : State.Board[move.From];

        ApplyBoardMove(move);
        var extraRemoved = Variant.CaptureEffect.Apply(this, move);
        UpdateCastlingRights();
        UpdateTurnCounters(move, movingPiece, extraRemoved);
        State.SideToMove = State.SideToMove.Opposite();
        State.Ext?.OnMoveApplied(State, move, Variant.Legality);
        return record;
    }

    // Writes the piece movement itself. En passant clears the pawn behind the target, and
    // castling moves king and rook together: both start squares are vacated first so a
    // Chess960 configuration where they stand adjacent or swapped cannot collide.
    private void ApplyBoardMove(Move move)
    {
        if (move.IsPlacement)
        {
            SetPiece(move.To, new Piece(State.SideToMove, move.Promotion));
            return;
        }

        var piece = State.Board[move.From];
        var mover = piece.Color;

        if ((move.Flags & MoveFlags.EnPassant) != 0)
        {
            var victimSquare = mover == Color.White ? move.To - 8 : move.To + 8;
            SetPiece(victimSquare, Piece.Empty);
        }

        if ((move.Flags & MoveFlags.Castle) != 0)
        {
            var kingSide = Squares.File(move.To) == 6;
            var rookFrom = State.CastlingGeometry.RookStart(mover, kingSide);
            var rookTo = State.CastlingGeometry.RookDestination(mover, kingSide);
            var rook = State.Board[rookFrom];
            SetPiece(move.From, Piece.Empty);
            SetPiece(rookFrom, Piece.Empty);
            SetPiece(move.To, piece);
            SetPiece(rookTo, rook);
            return;
        }

        SetPiece(move.From, Piece.Empty);
        var placed = (move.Flags & MoveFlags.Promotion) != 0
            ? new Piece(mover, move.Promotion)
            : piece;
        SetPiece(move.To, placed);
    }

    // Castling rights are derived rather than tracked: after every move a side keeps a
    // right only while its king and the corresponding rook still stand on their starting
    // squares. Deriving keeps Chess960 positions (rooks and king on arbitrary files) correct
    // without remembering which piece moved.
    private void UpdateCastlingRights()
    {
        var rights = State.Castling;
        if (rights == CastlingRights.None)
            return;

        var board = State.Board;
        var geometry = State.CastlingGeometry;
        for (var c = 0; c < 2; c++)
        {
            var color = (Color)c;
            var colorRights = rights.ForColor(color);
            if (colorRights == CastlingRights.None)
                continue;

            if (!IsRoyal(board[geometry.KingStart(color)], color))
                rights &= color == Color.White ? ~CastlingRights.White : ~CastlingRights.Black;
            if (!IsCastlingPartner(board[geometry.RookStart(color, true)], color))
                rights &= color == Color.White
                    ? ~CastlingRights.WhiteKingSide
                    : ~CastlingRights.BlackKingSide;
            if (!IsCastlingPartner(board[geometry.RookStart(color, false)], color))
                rights &= color == Color.White
                    ? ~CastlingRights.WhiteQueenSide
                    : ~CastlingRights.BlackQueenSide;
        }

        State.Castling = rights;
    }

    private static bool IsRoyal(Piece piece, Color color)
    {
        return !piece.IsEmpty && piece.Color == color && piece.Def is IRoyal;
    }

    private static bool IsCastlingPartner(Piece piece, Color color)
    {
        return !piece.IsEmpty && piece.Color == color && piece.Def is ICastlingPartner;
    }

    // The halfmove clock resets on moves by pieces that reset it (pawns) and on captures;
    // the en passant target exists only directly behind a pawn that just advanced two squares.
    private void UpdateTurnCounters(Move move, Piece movingPiece, bool extraRemoved)
    {
        var isCapture = (move.Flags & MoveFlags.Capture) != 0 || extraRemoved;
        if (move.IsPlacement || movingPiece.Def is IResetsHalfmoveClock || isCapture)
            State.HalfmoveClock = 0;
        else
            State.HalfmoveClock++;

        if (!move.IsPlacement && State.SideToMove == Color.Black)
            State.FullmoveNumber++;

        State.EnPassantSquare = (move.Flags & MoveFlags.DoublePush) != 0
            ? movingPiece.Color == Color.White ? move.From + 8 : move.From - 8
            : -1;
    }

    // Undoes BeginMove: replays the square writes in reverse, restores the saved scalars
    // (rights, en passant, counters, extension state) and flips the side to move back.
    private void RollbackMove(UndoRecord record)
    {
        State.RollbackChanges(
            record.ChangeOffset,
            record.PreviousWhiteKing,
            record.PreviousBlackKing);
        State.Castling = record.PreviousCastling;
        State.EnPassantSquare = record.PreviousEnPassant;
        State.HalfmoveClock = record.PreviousHalfmoveClock;
        State.FullmoveNumber = record.PreviousFullmoveNumber;
        State.Ext = record.PreviousExt;
        State.SideToMove = State.SideToMove.Opposite();
    }
}