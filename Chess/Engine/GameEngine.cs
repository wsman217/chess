namespace Chess.Engine;

using Variants;

public sealed class GameEngine : IPositionWriter
{
    private readonly List<Move> _pseudoMoves = [];
    private readonly List<Move> _legalMoves = [];
    private readonly List<UndoRecord> _undoStack = [];
    private readonly List<Move>[] _perftPseudo = new List<Move>[64];
    private readonly List<Move>[] _perftLegal = new List<Move>[64];
    private readonly Func<IReadOnlyList<Move>> _legalMovesSource;
    private Move _lastMove = Move.None;

    public IVariant Variant { get; }
    public GameState State { get; }

    public GameEngine(IVariant variant, GameState state)
    {
        Variant = variant;
        State = state;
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
        {
            Variant.Movement.GenerateMoves(State, pseudo);
        }

        Variant.Legality.PreFilter(State, pseudo);
        foreach (var candidate in pseudo)
        {
            if (SimulateMoveLegality(candidate))
            {
                legal.Add(candidate);
            }
        }

        return legal;
    }

    public bool TryMakeMove(Move move)
    {
        return TryMakeMove(move, out _, out _);
    }

    public bool TryMakeMove(Move move, out Move applied, out string san)
    {
        var legal = GetLegalMoves();

        applied = Move.None;
        san = "";
        foreach (var candidate in legal)
        {
            if (candidate.SameAction(move))
            {
                applied = candidate;
                break;
            }
        }

        if (applied == Move.None)
        {
            return false;
        }

        san = San.Generate(State, applied, legal);
        ApplyMove(applied);
        san += San.Suffix(
            State,
            Variant.Legality,
            () => GenerateLegalMoves(_pseudoMoves, _legalMoves));
        return true;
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
        State.RollbackChanges(record);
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

    /// <summary>
    /// Walks the full legal move tree to a given depth.
    /// </summary>
    /// <param name="depth">Depth at which to walk through.</param>
    /// <param name="level">The current move level.</param>
    /// <returns>How many legal moves at the depth.</returns>
    private long Perft(int depth, int level)
    {
        if (depth <= 0)
        {
            return 1;
        }
        var legal = GenerateLegalMoves(_perftPseudo[level], _perftLegal[level]);
        if (depth == 1)
        {
            return legal.Count;
        }
        long nodes = 0;
        foreach (var move in legal)
        {
            ApplyMove(move);
            nodes += Perft(depth - 1, level + 1);
            UnmakeMove();
        }

        return nodes;
    }

    private UndoRecord BeginMove(Move move)
    {
        var record = State.ToUndoRecord(move);
        State.ExtraState = State.ExtraState?.Clone();

        var movingPiece = move.IsPlacement
            ? new Piece(State.SideToMove, move.Promotion)
            : State.Board[move.From];

        ApplyBoardMove(move);
        var extraRemoved = Variant.CaptureEffect.Apply(this, move);
        UpdateCastlingRights();
        UpdateTurnCounters(move, movingPiece, extraRemoved);
        UpdateEnPassantSquare(move, movingPiece);
        State.SideToMove = State.SideToMove.Opposite();
        State.ExtraState?.OnMoveApplied(State, move, Variant.Legality);
        return record;
    }

    private void ApplyBoardMove(Move move)
    {
        if (move.IsPlacement)
        {
            SetPiece(move.To, new Piece(State.SideToMove, move.Promotion));
            return;
        }

        var piece = State.Board[move.From];
        var mover = piece.Color;

        if (move.Flags.HasFlag(MoveFlags.EnPassant))
        {
            var victimSquare = mover.IsWhite() ? Squares.TranslateRank(move.To, -1) : Squares.TranslateRank(move.To, 1);
            SetPiece(victimSquare, Piece.Empty);
        }

        if (move.Flags.HasFlag(MoveFlags.Castle))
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
        var placed = move.Flags.HasFlag(MoveFlags.Promotion) ? new Piece(mover, move.Promotion) : piece;
        SetPiece(move.To, placed);
    }

    private void UpdateCastlingRights()
    {
        var rights = State.Castling;
        if (rights == CastlingRights.None)
        {
            return;
        }

        var board = State.Board;
        var geometry = State.CastlingGeometry;
        for (var c = 0; c < 2; c++)
        {
            var color = (Color)c;
            if (rights.ForColor(color) == CastlingRights.None)
            {
                continue;
            }

            if (!IsRoyal(board[geometry.KingStart(color)], color))
            {
                rights = rights.RemoveFlag(color.IsWhite() ? CastlingRights.White : CastlingRights.Black);
            }

            if (!IsCastlingPartner(board[geometry.RookStart(color, true)], color))
            {
                rights = rights.RemoveFlag(color.IsWhite() ? CastlingRights.WhiteKingSide : CastlingRights.BlackKingSide);
            }

            if (!IsCastlingPartner(board[geometry.RookStart(color, false)], color))
            {
                rights = rights.RemoveFlag(color.IsWhite() ? CastlingRights.WhiteQueenSide : CastlingRights.BlackQueenSide);
            }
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

    private void UpdateTurnCounters(Move move, Piece movingPiece, bool extraRemoved)
    {
        var isCapture = move.Flags.HasFlag(MoveFlags.Capture) || extraRemoved;
        if (move.IsPlacement || movingPiece.Def is IResetsHalfMoveClock || isCapture)
        {
            State.HalfMoveClock = 0;
        }
        else
        {
            State.HalfMoveClock++;
        }

        if (!move.IsPlacement && State.SideToMove == Color.Black)
        {
            State.FullMoveNumber++;
        }
    }

    private void UpdateEnPassantSquare(Move move, Piece movingPiece)
    {
        State.EnPassantSquare = move.Flags.HasFlag(MoveFlags.DoublePush) 
            ? Squares.TranslateRank(move.From, movingPiece.Color.IsWhite() ? 1 : -1)
            : -1;
    }

    private bool SimulateMoveLegality(Move move)
    {
        var record = BeginMove(move);
        try
        {
            var mover = State.SideToMove.Opposite();
            return Variant.Legality.IsLegalAfterMove(State, mover);
        }
        finally
        {
            State.RollbackChanges(record);
        }
    }
}
