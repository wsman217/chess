using Chess.Engine.Pieces;
using Chess.Variants.PlacementChess;

namespace Chess.Tests;

using Engine;
using Variants;

public class TraySetupRulesTests
{
    private static GameState Arranging()
    {
        var state = new GameState(StandardPieces.Catalog);
        PlacementSetup.Instance.Apply(state, Random.Shared);
        return state;
    }

    private static void PlaceWhiteArmy(GameState state, TraySetupRules rules)
    {
        var standard = Fen.Parse(Fen.StandardPosition, state.Pieces);
        for (var square = 0; square < 32; square++)
        {
            var piece = standard.Board[square];
            if (!piece.IsEmpty)
                Assert.True(rules.TryApply(state, Color.White,
                    new Move(-1, square, MoveFlags.Placement, piece.Def!)));
        }
    }

    [Fact]
    public void FullPlacementRefusesUntilTheWholeArmyStands()
    {
        var state = Arranging();
        var rules = new TraySetupRules(requiresFullPlacement: true);

        Assert.Equal("Place all your pieces before finishing setup.",
            rules.NotReadyReason(state, Color.White));

        PlaceWhiteArmy(state, rules);

        Assert.Null(rules.NotReadyReason(state, Color.White));
        Assert.Empty(rules.Tray(state, Color.White)!);
    }

    [Fact]
    public void KingOnlyRulesLeaveTheRestOfTheArmyInTheTray()
    {
        var state = Arranging();
        var rules = new TraySetupRules(requiresFullPlacement: false);
        var king = state.Pieces.FindBySymbol('k')!;

        Assert.Equal("Place your king before finishing setup.",
            rules.NotReadyReason(state, Color.White));

        Assert.True(rules.TryApply(state, Color.White,
            new Move(-1, Squares.FromName("e1"), MoveFlags.Placement, king)));

        Assert.Null(rules.NotReadyReason(state, Color.White));
        Assert.Equal(15, rules.Tray(state, Color.White)!.Count);
    }

    [Fact]
    public void SetupWithoutATrayIsAlwaysReady()
    {
        var state = new GameState(StandardPieces.Catalog);
        var rules = new TraySetupRules(requiresFullPlacement: true);

        Assert.Null(rules.Tray(state, Color.White));
        Assert.Null(rules.NotReadyReason(state, Color.White));
        Assert.False(rules.TryApply(state, Color.White,
            new Move(-1, Squares.FromName("e1"), MoveFlags.Placement,
                state.Pieces.FindBySymbol('k')!)));
    }

    [Fact]
    public void EachSeatOnlyRevealsItsOwnHalf()
    {
        var rules = new TraySetupRules(requiresFullPlacement: true);

        Assert.True(rules.RevealsSquare(Color.White, Squares.FromName("a1")));
        Assert.False(rules.RevealsSquare(Color.White, Squares.FromName("a8")));
        Assert.True(rules.RevealsSquare(Color.Black, Squares.FromName("a8")));
        Assert.False(rules.RevealsSquare(Color.Black, Squares.FromName("a1")));
    }

    [Fact]
    public void CompletingSetupRecordsItInTheStateExtension()
    {
        var state = Arranging();
        var rules = new TraySetupRules(requiresFullPlacement: true);

        rules.OnSetupComplete(state);

        Assert.True(((PlacementState)state.ExtraState!).SetupComplete);
    }
}
