using Chess.Engine;
using Chess.Engine.Pieces;
using Chess.Variants;
using Chess.Variants.Superqueen;

namespace Chess.Tests;

public class SuperqueenTests
{
    private const string StartFen = "anbskbna/pppppppp/8/8/8/8/PPPPPPPP/ANBSKBNA w KQkq - 0 1";

    private static GameEngine CreateEngine(string fen) =>
        new(SuperqueenChess.Instance, Fen.Parse(fen, SuperqueenChess.Instance.Pieces));

    [Fact]
    public void Variant_IsRegistered()
    {
        Assert.Same(SuperqueenChess.Instance, VariantRegistry.Find("superqueen"));
    }

    [Fact]
    public void StartPosition_FillsBoardWithVariantPieces()
    {
        var state = Fen.Parse(StartFen, SuperqueenChess.Instance.Pieces);
        var board = state.Board;

        Assert.Equal('s', board[Squares.FromName("d1")].Def!.FenSymbol);
        Assert.Equal('s', board[Squares.FromName("d8")].Def!.FenSymbol);
        Assert.Equal('a', board[Squares.FromName("a1")].Def!.FenSymbol);
        Assert.Equal('a', board[Squares.FromName("h8")].Def!.FenSymbol);
        Assert.Equal(StandardPieces.King, board[Squares.FromName("e1")].Def);
    }

    [Fact]
    public void Superqueen_CombinesQueenSlidesAndKnightJumps()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/8/S3K3 w - - 0 1");
        var legal = engine.GetLegalMoves();

        Assert.Contains(legal, m => m.To == Squares.FromName("a8"));
        Assert.Contains(legal, m => m.To == Squares.FromName("b1"));
        Assert.Contains(legal, m => m.To == Squares.FromName("b2"));
        Assert.Contains(legal, m => m.To == Squares.FromName("b3"));
        Assert.Contains(legal, m => m.To == Squares.FromName("c2"));
        Assert.DoesNotContain(legal, m => m.To == Squares.FromName("g1"));
        Assert.DoesNotContain(legal, m => m.To == Squares.FromName("f4"));
    }

    [Fact]
    public void ShortRook_TravelsAtMostFourSquares()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/8/A3K3 w - - 0 1");
        var legal = engine.GetLegalMoves();

        Assert.Contains(legal, m => m.To == Squares.FromName("a5"));
        Assert.DoesNotContain(legal, m => m.To == Squares.FromName("a6"));
        Assert.DoesNotContain(legal, m => m.To == Squares.FromName("a7"));
    }

    [Fact]
    public void ShortRook_CapturesAtFourButNotFive()
    {
        var closeCapture = CreateEngine("4k3/8/8/n7/8/8/8/A3K3 w - - 0 1");
        Assert.Contains(
            closeCapture.GetLegalMoves(),
            m => m.To == Squares.FromName("a5") && m.IsCapture);

        var tooFar = CreateEngine("4k3/8/n7/8/8/8/8/A3K3 w - - 0 1");
        Assert.DoesNotContain(
            tooFar.GetLegalMoves(),
            m => m.To == Squares.FromName("a6") && m.IsCapture);
        Assert.Contains(tooFar.GetLegalMoves(), m => m.To == Squares.FromName("a5"));
    }

    [Fact]
    public void Castling_WorksWithShortRook()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/8/4K2A w K - 0 1");
        var castle = engine.GetLegalMoves()
            .Single(m => (m.Flags & MoveFlags.Castle) != 0);
        Assert.Equal(Squares.FromName("e1"), castle.From);
        Assert.Equal(Squares.FromName("g1"), castle.To);

        Assert.True(engine.TryMakeMove(castle));
        Assert.Equal(StandardPieces.King, engine.State.Board[Squares.FromName("g1")].Def);
        Assert.Equal(
            SuperqueenChess.Instance.Pieces.FindBySymbol('a'),
            engine.State.Board[Squares.FromName("f1")].Def);
    }

    [Fact]
    public void Pawn_PromotesIntoVariantsOwnPieces()
    {
        var engine = CreateEngine("8/4P3/8/3k4/8/8/8/4K3 w - - 0 1");
        var symbols = engine.GetLegalMoves()
            .Where(m => m.Flags.HasFlag(MoveFlags.Promotion))
            .Select(m => m.Promotion!.FenSymbol)
            .OrderBy(c => c)
            .ToArray();

        Assert.Equal("abns", new string(symbols));
    }

    [Fact]
    public void Promotion_SanUsesSuperqueenLetter()
    {
        var engine = CreateEngine("8/4P3/8/3k4/8/8/8/4K3 w - - 0 1");
        var move = engine.GetLegalMoves()
            .Single(m => m.Flags.HasFlag(MoveFlags.Promotion) && m.Promotion!.FenSymbol == 's');

        Assert.True(engine.TryMakeMove(move, out _, out var san));
        Assert.Equal("e8=A", san);
    }

    [Fact]
    public void Promotion_SanUsesShortRookLetter()
    {
        var engine = CreateEngine("8/4P3/8/3k4/8/8/8/4K3 w - - 0 1");
        var move = engine.GetLegalMoves()
            .Single(m => m.Flags.HasFlag(MoveFlags.Promotion) && m.Promotion!.FenSymbol == 'a');

        Assert.True(engine.TryMakeMove(move, out _, out var san));
        Assert.Equal("e8=R", san);
    }

    [Fact]
    public void San_UsesVariantPieceLetters()
    {
        var engine = CreateEngine("4k3/8/8/8/8/8/8/S2AK3 w - - 0 1");

        Assert.True(engine.TryMakeMove(
            new Move(Squares.FromName("a1"), Squares.FromName("b3")),
            out _,
            out var superqueenSan));
        Assert.Equal("Ab3", superqueenSan);
    }

    [Fact]
    public void Fen_RoundTripsVariantPositions()
    {
        var start = Fen.Parse(StartFen, SuperqueenChess.Instance.Pieces);
        Assert.Equal(StartFen, Fen.Generate(start));

        const string custom = "4k3/8/8/8/8/8/8/S2aK3 w - - 0 1";
        var state = Fen.Parse(custom, SuperqueenChess.Instance.Pieces);
        Assert.Equal(custom, Fen.Generate(state));
    }

    [Theory]
    [InlineData(1, 22)]
    [InlineData(2, 484)]
    public void Perft_MatchesExpectedCounts(int depth, long expected)
    {
        var engine = GameEngine.Create(SuperqueenChess.Instance);
        Assert.Equal(expected, engine.Perft(depth));
    }
}
