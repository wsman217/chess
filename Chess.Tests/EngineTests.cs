using Chess.Engine;
using Chess.Engine.Pieces;
using Chess.Variants.Standard;

namespace Chess.Tests;

public class EngineTests
{
    private static GameEngine CreateEngine(string fen) =>
        new(StandardChess.Instance, Fen.Parse(fen));

    [Fact]
    public void InitialPosition_HasTwentyLegalMoves()
    {
        var engine = GameEngine.Create(StandardChess.Instance);
        Assert.Equal(20, engine.GetLegalMoves().Count);
    }

    [Fact]
    public void Fen_RoundTrips()
    {
        var engine = GameEngine.Create(StandardChess.Instance);
        Assert.Equal(Fen.StandardPosition, Fen.Generate(engine.State));
    }

    [Fact]
    public void MakeMove_ThenUnmake_RestoresPositionExactly()
    {
        var engine = CreateEngine("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
        var before = Fen.Generate(engine.State);
        var legal = engine.GetLegalMoves();

        foreach (var move in legal)
        {
            engine.ApplyMove(move);
            engine.UnmakeMove();
            Assert.Equal(before, Fen.Generate(engine.State));
        }
    }

    [Fact]
    public void TryMakeMove_RejectsIllegalMove()
    {
        var engine = GameEngine.Create(StandardChess.Instance);
        var pawnTwo = new Move(Squares.FromName("e2"), Squares.FromName("e4"));
        Assert.True(engine.TryMakeMove(pawnTwo));

        var whiteToMoveAgain = new Move(Squares.FromName("d2"), Squares.FromName("d4"));
        Assert.False(engine.TryMakeMove(whiteToMoveAgain));
    }

    [Fact]
    public void FoolMate_EndsGameAsCheckmate()
    {
        var engine = GameEngine.Create(StandardChess.Instance);
        Play(engine, "f2", "f3");
        Play(engine, "e7", "e5");
        Play(engine, "g2", "g4");
        Play(engine, "d8", "h4");

        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.Checkmate, result.Reason);
        Assert.Equal(Color.Black, result.Winner);
    }

    [Fact]
    public void Stalemate_IsDraw()
    {
        var engine = CreateEngine("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.Stalemate, result.Reason);
        Assert.True(result.IsDraw);
    }

    [Fact]
    public void Castling_Kingside_GeneratesCastleMove()
    {
        var engine = CreateEngine("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var legal = engine.GetLegalMoves();
        var castle = Assert.Single(legal, m => m.Flags.HasFlag(MoveFlags.Castle) && m.To == Squares.FromName("g1"));
        engine.ApplyMove(castle);

        Assert.Equal(StandardPieces.King, engine.State.Board[Squares.FromName("g1")].Def);
        Assert.Equal(StandardPieces.Rook, engine.State.Board[Squares.FromName("f1")].Def);
        Assert.Equal(CastlingRights.None, engine.State.Castling.ForColor(Color.White));
        Assert.Equal(CastlingRights.Black, engine.State.Castling.ForColor(Color.Black));
    }

    [Fact]
    public void Castling_Queenside_GeneratesCastleMove()
    {
        var engine = CreateEngine("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var legal = engine.GetLegalMoves();
        var castle = Assert.Single(legal, m => m.Flags.HasFlag(MoveFlags.Castle) && m.To == Squares.FromName("c1"));
        engine.ApplyMove(castle);

        Assert.Equal(StandardPieces.King, engine.State.Board[Squares.FromName("c1")].Def);
        Assert.Equal(StandardPieces.Rook, engine.State.Board[Squares.FromName("d1")].Def);
    }

    [Fact]
    public void Castling_Kingside_IsBlockedWhenKingPassesThroughAttack()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/6r1/R3K2R w KQ - 0 1");
        var legal = engine.GetLegalMoves();
        Assert.DoesNotContain(legal, m =>
            m.Flags.HasFlag(MoveFlags.Castle) && m.To == Squares.FromName("g1"));
        Assert.Contains(legal, m =>
            m.Flags.HasFlag(MoveFlags.Castle) && m.To == Squares.FromName("c1"));
    }

    [Fact]
    public void EnPassant_CaptureIsGeneratedAndApplied()
    {
        var engine = CreateEngine("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
        var legal = engine.GetLegalMoves();
        var ep = Assert.Single(legal, m => m.Flags.HasFlag(MoveFlags.EnPassant));
        engine.ApplyMove(ep);

        Assert.True(engine.State.Board[Squares.FromName("d5")].IsEmpty);
        Assert.Equal(StandardPieces.Pawn, engine.State.Board[Squares.FromName("d6")].Def);
    }

    [Fact]
    public void Promotion_GeneratesAllChoices()
    {
        var engine = CreateEngine("8/P6k/8/8/8/8/8/K7 w - - 0 1");
        var legal = engine.GetLegalMoves();
        var promotions = legal.Where(m => m.Flags.HasFlag(MoveFlags.Promotion)).ToList();
        Assert.Equal(4, promotions.Count);
        Assert.Contains(promotions, m => m.Promotion == StandardPieces.Queen);
        Assert.Contains(promotions, m => m.Promotion == StandardPieces.Knight);
        Assert.Contains(promotions, m => m.Promotion == StandardPieces.Rook);
        Assert.Contains(promotions, m => m.Promotion == StandardPieces.Bishop);
    }

    [Fact]
    public void Check_IsDetectedForSideToMove()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/4r3/4K3 w - - 0 1");
        Assert.True(engine.IsInCheck(Color.White));
        Assert.False(engine.IsInCheck(Color.Black));
    }

    [Fact]
    public void KingCannotMoveIntoCheck()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/4r3/4K3 w - - 0 1");
        var legal = engine.GetLegalMoves();
        Assert.DoesNotContain(legal, m =>
            m.From == Squares.FromName("e1") && m.To == Squares.FromName("d2"));
        Assert.DoesNotContain(legal, m =>
            m.From == Squares.FromName("e1") && m.To == Squares.FromName("f2"));
        Assert.Contains(legal, m =>
            m.From == Squares.FromName("e1") && m.To == Squares.FromName("e2"));
        Assert.Contains(legal, m =>
            m.From == Squares.FromName("e1") && m.To == Squares.FromName("d1"));
    }

    [Fact]
    public void FiftyMoveRule_IsDraw()
    {
        var engine = CreateEngine("7k/8/8/8/8/6N1/8/5K2 w - - 99 1");
        var legal = engine.GetLegalMoves();
        Assert.NotEmpty(legal);
        engine.ApplyMove(legal[0]);
        var result = engine.GetResult();
        Assert.NotNull(result);
        Assert.Equal(GameResultReason.FiftyMove, result.Reason);
        Assert.True(result.IsDraw);
    }

    private static void Play(GameEngine engine, string from, string to)
    {
        var move = new Move(Squares.FromName(from), Squares.FromName(to));
        Assert.True(engine.TryMakeMove(move), $"Expected legal move {from}-{to}");
    }
}
