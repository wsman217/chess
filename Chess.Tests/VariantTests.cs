using Chess.Engine;
using Chess.Engine.Pieces;
using Chess.Models;
using Chess.Services;
using Chess.Variants;
using Chess.Variants.Antichess;
using Chess.Variants.Atomic;
using Chess.Variants.Chess960;
using Chess.Variants.KingOfTheHill;
using Chess.Variants.ThreeCheck;

namespace Chess.Tests;

public class VariantTests
{
    private static GameEngine CreateEngine(IVariant variant, string fen) =>
        new(variant, Fen.Parse(fen, variant.Pieces));

    private static void Play(GameEngine engine, string from, string to)
    {
        var move = new Move(Squares.FromName(from), Squares.FromName(to));
        Assert.True(engine.TryMakeMove(move), $"Expected legal move {from}-{to}");
    }

    [Fact]
    public void Atomic_CaptureExplodesNearbyPieces()
    {
        var engine = CreateEngine(Atomic.Instance, "4k3/8/8/3nr3/4P3/8/8/4K3 w - - 0 1");
        Play(engine, "e4", "d5");

        var board = engine.State.Board;
        Assert.True(board[Squares.FromName("d5")].IsEmpty);
        Assert.True(board[Squares.FromName("e5")].IsEmpty);
        Assert.True(board[Squares.FromName("e4")].IsEmpty);
        Assert.False(board[Squares.FromName("e8")].IsEmpty);
    }

    [Fact]
    public void Atomic_CaptureThatExplodesOwnKingIsIllegal()
    {
        var engine = CreateEngine(Atomic.Instance, "4k3/8/8/3n4/2K1P3/8/8/8 w - - 0 1");
        var legal = engine.GetLegalMoves();

        Assert.DoesNotContain(legal, move =>
            move.From == Squares.FromName("e4") && move.To == Squares.FromName("d5"));
        Assert.Contains(legal, move =>
            move.From == Squares.FromName("e4") && move.To == Squares.FromName("e5"));
    }

    [Fact]
    public void Atomic_KingsMayBeAdjacent()
    {
        var state = Fen.Parse("8/8/8/8/3Kk3/8/8/8 b - - 0 1");
        var atomic = CreateEngine(Atomic.Instance, "8/8/8/8/3Kk3/8/8/8 b - - 0 1");
        Assert.False(atomic.IsInCheck(Color.Black));

        var standard = new KingSafetyLegality();
        Assert.True(standard.IsInCheck(state, Color.Black));
    }

    [Fact]
    public void Atomic_ExplodingEnemyKingWins()
    {
        var engine = CreateEngine(Atomic.Instance, "8/8/3k4/4P3/8/8/8/4K3 w - - 0 1");
        Play(engine, "e5", "d6");

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.KingExploded, result.Reason);
        Assert.Equal(Color.White, result.Winner);
    }

    [Fact]
    public void Antichess_CaptureIsCompulsory()
    {
        var engine = CreateEngine(Antichess.Instance, "4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1");
        var legal = engine.GetLegalMoves();

        Assert.Single(legal);
        Assert.True(legal[0].IsCapture);
        Assert.Equal(Squares.FromName("e4"), legal[0].From);
        Assert.Equal(Squares.FromName("d5"), legal[0].To);
    }

    [Fact]
    public void Antichess_StalemateWinsForSideToMove()
    {
        var engine = CreateEngine(Antichess.Instance, "7K/8/8/8/8/8/pp6/kp6 b - - 0 1");
        Assert.Empty(engine.GetLegalMoves());

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.Stalemate, result.Reason);
        Assert.Equal(Color.Black, result.Winner);
    }

    [Fact]
    public void Antichess_LosingAllPiecesWins()
    {
        var engine = CreateEngine(Antichess.Instance, "8/8/8/8/8/8/8/4k3 w - - 0 1");

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.NoPieces, result.Reason);
        Assert.Equal(Color.White, result.Winner);
    }

    [Fact]
    public void Antichess_KingPromotionIsAllowed()
    {
        var engine = CreateEngine(Antichess.Instance, "7k/4P3/8/8/8/8/8/4K3 w - - 0 1");
        var legal = engine.GetLegalMoves();

        var promotions = legal
            .Where(move => move.To == Squares.FromName("e8"))
            .ToList();
        Assert.Equal(5, promotions.Count);
        Assert.Contains(promotions, move => move.Promotion == StandardPieces.King);
    }

    [Fact]
    public void Koth_KingReachingHillWins()
    {
        var engine = CreateEngine(KingOfTheHill.Instance, "7k/8/8/8/8/3K4/8/8 w - - 0 1");
        Play(engine, "d3", "d4");

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.KingOnHill, result.Reason);
        Assert.Equal(Color.White, result.Winner);
    }

    [Fact]
    public void Koth_KingOffHillDoesNotEndGame()
    {
        var engine = CreateEngine(KingOfTheHill.Instance, "7k/8/8/8/8/3K4/8/8 w - - 0 1");
        Play(engine, "d3", "c3");

        Assert.Null(engine.GetResult());
    }

    [Fact]
    public void ThreeCheck_CountsChecksAndThirdWins()
    {
        var state = Fen.Parse("7k/8/8/8/8/8/8/4K2Q w - - 0 1");
        state.ExtraState = new ThreeCheckState();
        var engine = new GameEngine(ThreeCheck.Instance, state);

        Play(engine, "h1", "h5");
        Assert.Equal(1, Checks(engine).WhiteChecks);
        Play(engine, "h8", "g8");

        Play(engine, "h5", "e8");
        Assert.Equal(2, Checks(engine).WhiteChecks);
        Play(engine, "g8", "h7");

        Play(engine, "e8", "e7");
        Assert.Equal(3, Checks(engine).WhiteChecks);

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.ThreeChecks, result.Reason);
        Assert.Equal(Color.White, result.Winner);
    }

    private static ThreeCheckState Checks(GameEngine engine) =>
        (ThreeCheckState)engine.State.ExtraState!;

    [Fact]
    public void ThreeCheck_CountsSurfaceInDto()
    {
        var state = Fen.Parse(Fen.StandardPosition);
        state.ExtraState = new ThreeCheckState { WhiteChecks = 2, BlackChecks = 1 };
        var engine = new GameEngine(ThreeCheck.Instance, state);
        var game = new GameStoreDto("x", ThreeCheck.Instance, engine) { Status = GameStatus.Active };

        var dto = GameSnapshot.Build(game, null);
        Assert.Equal(2, dto.WhiteChecks);
        Assert.Equal(1, dto.BlackChecks);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(960)]
    public void Chess960_BackRankSatisfiesConstraints(int seed)
    {
        var state = new GameState();
        Chess960Setup.Instance.Apply(state, new Random(seed));

        var backRank = new PieceDefinition?[8];
        var oppositeBackRank = new PieceDefinition?[8];
        for (var file = 0; file < 8; file++)
        {
            backRank[file] = state.Board[Squares.Make(file, 0)].Def;
            oppositeBackRank[file] = state.Board[Squares.Make(file, 7)].Def;
        }

        Assert.Equal(backRank, oppositeBackRank);

        var kingFile = Array.FindIndex(backRank, def => def is IRoyal);
        var rookFiles = FilesOf(backRank, def => def is ICastlingPartner);
        Assert.Equal(2, rookFiles.Length);
        Assert.True(rookFiles[0] < kingFile);
        Assert.True(kingFile < rookFiles[1]);

        var bishopFiles = FilesOf(backRank, def => def == StandardPieces.Bishop);
        Assert.Equal(2, bishopFiles.Length);
        Assert.NotEqual(bishopFiles[0] % 2, bishopFiles[1] % 2);
    }

    [Fact]
    public void Chess960_CastleMovesGeneratedWhenPathClear()
    {
        var engine = GameEngine.Create(Chess960.Instance, new Random(42));
        var state = engine.State;
        var geometry = state.CastlingGeometry;
        var keep = new HashSet<int>
        {
            geometry.WhiteKingStart,
            geometry.WhiteKingRookStart,
            geometry.WhiteQueenRookStart,
            state.Board.KingSquare(Color.Black),
        };
        for (var square = 0; square < Squares.Count; square++)
        {
            if (!keep.Contains(square))
                state.RecordSet(square, Piece.Empty);
        }

        var castles = engine.GetLegalMoves()
            .Where(move => (move.Flags & MoveFlags.Castle) != 0)
            .ToList();
        Assert.Equal(2, castles.Count);
    }

    private static int[] FilesOf(PieceDefinition?[] backRank, Func<PieceDefinition?, bool> match)
    {
        var files = new List<int>();
        for (var file = 0; file < backRank.Length; file++)
        {
            if (match(backRank[file]))
                files.Add(file);
        }
        return files.ToArray();
    }
}
