using Chess.Engine.Pieces;
using Chess.Variants.Antichess;
using Chess.Variants.Atomic;
using Chess.Variants.Chess960;
using Chess.Variants.Standard;

namespace Chess.Tests;

using Engine;
using Variants;

public class SanTests
{
    [Fact]
    public void PawnPushIsBareTarget()
    {
        Assert.Equal("e4", Script.Start().Move("e2", "e4").Last);
    }

    [Fact]
    public void KnightMoveIsLetterAndTarget()
    {
        Assert.Equal("Nf3", Script.Start().Move("g1", "f3").Last);
    }

    [Fact]
    public void PawnCaptureCarriesItsFile()
    {
        var script = new Script("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1")
            .Move("e4", "d5");
        Assert.Equal("exd5", script.Last);
    }

    [Fact]
    public void EnPassantCaptureReadsLikeAnyPawnCapture()
    {
        var script = new Script("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1")
            .Move("e5", "d6");
        Assert.Equal("exd6", script.Last);
    }

    [Fact]
    public void PromotionCarriesThePieceAndCheck()
    {
        var script = new Script("k7/6P1/8/8/8/8/8/4K3 w - - 0 1")
            .Move("g7", "g8=Q");
        Assert.Equal("g8=Q+", script.Last);
    }

    [Fact]
    public void CastlingReadsAsShortForm()
    {
        const string fen = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
        Assert.Equal("O-O", new Script(fen).Move("e1", "g1").Last);
        Assert.Equal("O-O-O", new Script(fen).Move("e1", "c1").Last);
        Assert.Equal("O-O", new Script(fen, Chess960.Instance).Move("e1", "g1").Last);
        Assert.Equal("O-O-O", new Script(fen, Chess960.Instance).Move("e1", "c1").Last);
    }

    [Fact]
    public void Chess960KingStandingOnItsDestinationStillCastles()
    {
        var script = new Script("4k3/8/8/8/8/8/8/6KR w K - 0 1", Chess960.Instance)
            .Move("g1", "g1");

        Assert.Equal("O-O", script.Last);
        var board = script.Engine.State.Board;
        Assert.Equal(StandardPieces.King, board[Squares.FromName("g1")].Def);
        Assert.Equal(StandardPieces.Rook, board[Squares.FromName("f1")].Def);
        Assert.True(board[Squares.FromName("h1")].IsEmpty);
    }

    [Fact]
    public void CheckAppendsPlusWhenAReplyExists()
    {
        var script = new Script("4k3/8/8/8/8/8/8/R3K3 w - - 0 1")
            .Move("a1", "a8");
        Assert.Equal("Ra8+", script.Last);
    }

    [Fact]
    public void MateAppendsHash()
    {
        var script = Script.Start()
            .Move("f2", "f3")
            .Move("e7", "e5")
            .Move("g2", "g4")
            .Move("d8", "h4");
        Assert.Equal("Qh4#", script.Last);
    }

    [Fact]
    public void FileDisambiguatesKnights()
    {
        var script = new Script("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1")
            .Move("b1", "d2");
        Assert.Equal("Nbd2", script.Last);
    }

    [Fact]
    public void RankDisambiguatesRooks()
    {
        var script = new Script("7k/8/8/8/8/R7/8/R3K3 w - - 0 1")
            .Move("a1", "a2");
        Assert.Equal("R1a2", script.Last);
    }

    [Fact]
    public void StalemateProducesNoSuffix()
    {
        var script = new Script("7k/8/5Q2/6K1/8/8/8/8 w - - 0 1")
            .Move("f6", "f7");

        Assert.Equal("Qf7", script.Last);
        var result = script.Engine.GetResult();
        Assert.NotNull(result);
        Assert.True(result!.IsDraw);
    }

    [Fact]
    public void AtomicExplosionPrintsNoSuffix()
    {
        var script = new Script("4k3/3p4/8/1B6/8/8/8/4K3 w - - 0 1", Atomic.Instance)
            .Move("b5", "d7");
        Assert.Equal("Bxd7", script.Last);
    }

    [Fact]
    public void AntichessNeverPrintsCheck()
    {
        var script = new Script("4k3/8/8/8/8/8/8/R3K3 w - - 0 1", Antichess.Instance)
            .Move("a1", "a8");
        Assert.Equal("Ra8", script.Last);
    }

    private sealed class Script
    {
        private readonly GameEngine _engine;
        private readonly List<string> _sans = new();

        private Script(GameEngine engine)
        {
            _engine = engine;
        }

        public Script(string fen, IVariant? variant = null)
            : this(new GameEngine(
                variant ?? StandardChess.Instance,
                Fen.Parse(fen, (variant ?? StandardChess.Instance).Pieces)))
        {
        }

        public static Script Start()
        {
            return new Script(Fen.StandardPosition);
        }

        public GameEngine Engine => _engine;

        public string Last => _sans[^1];

        public Script Move(string from, string to)
        {
            var toName = to;
            PieceDefinition? promotion = null;
            var eq = to.IndexOf('=');
            if (eq >= 0)
            {
                toName = to[..eq];
                promotion = to[eq + 1] switch
                {
                    'Q' => StandardPieces.Queen,
                    'R' => StandardPieces.Rook,
                    'B' => StandardPieces.Bishop,
                    'N' => StandardPieces.Knight,
                    'K' => StandardPieces.King,
                    _ => null
                };
            }

            var move = new Move(
                Squares.FromName(from),
                Squares.FromName(toName),
                MoveFlags.None,
                promotion);
            Assert.True(
                _engine.TryMakeMove(move, out _, out var san),
                $"Expected legal move {from}-{to}");
            _sans.Add(san);
            return this;
        }
    }
}
