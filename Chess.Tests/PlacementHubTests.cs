namespace Chess.Tests;

using Chess.Engine;
using Chess.Hubs;
using Chess.Models;
using Chess.Services;

public class PlacementHubTests
{
    private sealed class PlacementFixture
    {
        public GameStore Store { get; } = new();
        public Dictionary<string, IGameClient> Registry { get; } = new(StringComparer.Ordinal);

        public (GameHub hub, RecordingClient client) Join(string connectionId, string gameId)
        {
            var client = new RecordingClient();
            Registry[connectionId] = client;
            var hub = new GameHub(Store)
            {
                Context = new FakeHubContext(connectionId),
                Clients = new FakeClients<IGameClient>(Registry) { Caller = client },
                ReconnectGraceMs = 0,
            };
            return (hub, client);
        }
    }

    private static async Task<(GameHub whiteHub, RecordingClient whiteClient, GameHub blackHub, RecordingClient blackClient, Game game)>
        StartSetup(PlacementFixture fx)
    {
        var game = fx.Store.Create("placement")!;
        var (whiteHub, whiteClient) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);
        return (whiteHub, whiteClient, blackHub, blackClient, game);
    }

    [Fact]
    public async Task SecondPlayerJoinEntersSetupPhase()
    {
        var fx = new PlacementFixture();
        var (_, whiteClient, _, blackClient, _) = await StartSetup(fx);

        Assert.Equal("setup", whiteClient.LastUpdated!.Status);
        Assert.Equal("setup", blackClient.LastUpdated!.Status);
        Assert.False(whiteClient.LastUpdated.SetupDone);
        Assert.False(whiteClient.LastUpdated.OpponentSetupDone);

        var whiteMoves = whiteClient.LastUpdated.LegalMoves;
        Assert.NotEmpty(whiteMoves);
        Assert.All(whiteMoves, move =>
        {
            Assert.True(move.From < 32);
            Assert.True(move.To < 32);
        });

        var blackMoves = blackClient.LastUpdated.LegalMoves;
        Assert.NotEmpty(blackMoves);
        Assert.All(blackMoves, move =>
        {
            Assert.True(move.From >= 32);
            Assert.True(move.To >= 32);
        });
    }

    [Fact]
    public async Task SetupMoveIsHiddenFromOpponent()
    {
        var fx = new PlacementFixture();
        var (whiteHub, whiteClient, _, blackClient, game) = await StartSetup(fx);

        await whiteHub.MakeMove(Squares.FromName("b1"), Squares.FromName("a3"), null);

        Assert.NotNull(whiteClient.LastUpdated);
        Assert.NotNull(blackClient.LastUpdated);
        Assert.Empty(whiteClient.LastUpdated!.History);

        var whiteRows = whiteClient.LastUpdated.Fen.Split(' ')[0].Split('/');
        Assert.Equal("N7", whiteRows[5]);
        Assert.Equal("R1BQKBNR", whiteRows[7]);

        var blackRows = blackClient.LastUpdated!.Fen.Split(' ')[0].Split('/');
        Assert.Equal("8", blackRows[5]);
        Assert.Equal("RNBQKBNR", blackRows[7]);

        var spectatorRows = GameSnapshot.Build(game, null).Fen.Split(' ')[0].Split('/');
        Assert.Equal("8", spectatorRows[5]);
        Assert.Equal("RNBQKBNR", spectatorRows[7]);
    }

    [Fact]
    public async Task MovingOpponentPieceIsRejected()
    {
        var fx = new PlacementFixture();
        var (whiteHub, whiteClient, _, _, _) = await StartSetup(fx);

        await whiteHub.MakeMove(Squares.FromName("b8"), Squares.FromName("a6"), null);
        Assert.Equal("Move is not allowed.", whiteClient.LastError);

        await whiteHub.MakeMove(Squares.FromName("a2"), Squares.FromName("a5"), null);
        Assert.Equal("Move is not allowed.", whiteClient.LastError);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w - - 0 1",
            whiteClient.LastUpdated!.Fen);
    }

    [Fact]
    public async Task FinishSetupWaitsForBothPlayers()
    {
        var fx = new PlacementFixture();
        var (whiteHub, whiteClient, _, blackClient, _) = await StartSetup(fx);

        await whiteHub.FinishSetup();

        Assert.Equal("setup", whiteClient.LastUpdated!.Status);
        Assert.True(whiteClient.LastUpdated.SetupDone);
        Assert.False(whiteClient.LastUpdated.OpponentSetupDone);
        Assert.Equal("setup", blackClient.LastUpdated!.Status);
        Assert.True(blackClient.LastUpdated.OpponentSetupDone);
        Assert.False(blackClient.LastUpdated.SetupDone);
    }

    [Fact]
    public async Task BothPlayersFinishingSetupStartsTheGame()
    {
        var fx = new PlacementFixture();
        var (whiteHub, whiteClient, blackHub, blackClient, _) = await StartSetup(fx);

        await whiteHub.FinishSetup();
        await blackHub.FinishSetup();

        Assert.Equal("active", whiteClient.LastUpdated!.Status);
        Assert.Equal("active", blackClient.LastUpdated!.Status);
        Assert.True(whiteClient.LastUpdated.SetupDone);
        Assert.True(whiteClient.LastUpdated.OpponentSetupDone);
        Assert.True(blackClient.LastUpdated.SetupDone);
        Assert.True(blackClient.LastUpdated.OpponentSetupDone);

        Assert.Equal(20, whiteClient.LastUpdated.LegalMoves.Count);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w - - 0 1",
            whiteClient.LastUpdated.Fen);
        Assert.Equal("white", whiteClient.LastUpdated.Turn);
    }

    [Fact]
    public async Task ThirdPlayerCannotJoinDuringSetup()
    {
        var fx = new PlacementFixture();
        var (_, _, _, _, game) = await StartSetup(fx);

        var (hub3, client3) = fx.Join("c3", game.Id);
        var dto = await hub3.JoinGame(game.Id);
        Assert.Null(dto);
        Assert.NotNull(client3.LastError);
    }
}
