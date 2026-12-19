using Chess.Engine;
using Chess.Variants.Blind;

namespace Chess.Tests;

public class BlindTests
{
    [Fact]
    public void Blind_SpectatorFenRevealsNoSquares()
    {
        var state = Fen.Parse(Fen.StandardPosition);
        var placement = BlindView.Instance.RenderFen(state, null).Split(' ')[0];

        Assert.Equal(
            "????????/????????/????????/????????/????????/????????/????????/????????",
            placement);
    }

    [Fact]
    public void Blind_PlayerSeesOwnPiecesAndMasksOpponentsAsPawns()
    {
        var state = Fen.Parse(Fen.StandardPosition);

        var whitePlacement = BlindView.Instance.RenderFen(state, Color.White).Split(' ')[0];
        Assert.Equal(
            "pppppppp/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR",
            whitePlacement);

        var blackPlacement = BlindView.Instance.RenderFen(state, Color.Black).Split(' ')[0];
        Assert.Equal(
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/PPPPPPPP",
            blackPlacement);
    }
}
