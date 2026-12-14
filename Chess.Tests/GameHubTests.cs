namespace Chess.Tests;

using System.Security.Claims;
using Chess.Engine;
using Chess.Hubs;
using Chess.Models;
using Chess.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;

public sealed class RecordingClient : IGameClient
{
    public List<string> Events { get; } = new();

    public GameDto? LastUpdated { get; private set; }
    public ResultDto? LastEnded { get; private set; }
    public string? LastError { get; private set; }
    public string? LastDrawOffer { get; private set; }

    public Task GameUpdated(GameDto dto)
    {
        LastUpdated = dto;
        Events.Add("GameUpdated");
        return Task.CompletedTask;
    }

    public Task OpponentJoined(GameDto dto)
    {
        Events.Add("OpponentJoined");
        return Task.CompletedTask;
    }

    public Task OpponentLeft()
    {
        Events.Add("OpponentLeft");
        return Task.CompletedTask;
    }

    public Task DrawOffered(string by)
    {
        LastDrawOffer = by;
        Events.Add("DrawOffered");
        return Task.CompletedTask;
    }

    public Task GameEnded(ResultDto result)
    {
        LastEnded = result;
        Events.Add("GameEnded");
        return Task.CompletedTask;
    }

    public Task Error(string message)
    {
        LastError = message;
        Events.Add("Error");
        return Task.CompletedTask;
    }
}

public sealed class FakeHubContext : HubCallerContext
{
    private readonly Dictionary<object, object?> _items = new();

    public FakeHubContext(string connectionId)
    {
        ConnectionId = connectionId;
    }

    public override string ConnectionId { get; }
    public override string? UserIdentifier => null;
    public override ClaimsPrincipal User => new();
    public override IDictionary<object, object?> Items => _items;
    public override IFeatureCollection Features { get; } = new FeatureCollection();
    public override CancellationToken ConnectionAborted => CancellationToken.None;

    public override void Abort()
    {
    }
}

public sealed class FakeClients<T> : IHubCallerClients<T> where T : class
{
    private readonly Dictionary<string, T> _registry;

    public FakeClients(Dictionary<string, T> registry)
    {
        _registry = registry;
    }

    public T Caller { get; set; } = null!;

    public T All => throw new NotSupportedException();
    public T AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public T Others => throw new NotSupportedException();

    public T Client(string connectionId) => _registry[connectionId];

    public T Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
    public T Group(string groupName) => throw new NotSupportedException();
    public T GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public T Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
    public T GroupMany(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
    public T OthersInGroup(string groupName) => throw new NotSupportedException();
    public T OthersInGroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public T User(string userId) => throw new NotSupportedException();
    public T Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
}

public class GameHubTests
{
    private sealed class HubFixture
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

    [Fact]
    public async Task CreateJoinStartsGame()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard");
        Assert.NotNull(game);

        var (whiteHub, whiteClient) = fx.Join("conn-white", game!.Id);
        var whiteDto = await whiteHub.JoinGame(game.Id);
        Assert.NotNull(whiteDto);
        Assert.Equal("white", whiteDto!.You);
        Assert.Equal("waiting", whiteDto.Status);
        Assert.False(whiteDto.BlackPresent);

        var (blackHub, blackClient) = fx.Join("conn-black", game.Id);
        var blackDto = await blackHub.JoinGame(game.Id);
        Assert.NotNull(blackDto);
        Assert.Equal("black", blackDto!.You);
        Assert.Equal("active", blackDto.Status);

        Assert.Contains("OpponentJoined", whiteClient.Events);
        Assert.True(whiteClient.LastUpdated!.BlackPresent);
        Assert.Equal(20, blackDto.LegalMoves.Count);
        Assert.Equal(Fen.StartPosition, blackDto.Fen);
    }

    [Fact]
    public async Task FullGameRejectsThirdPlayer()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (hub1, _) = fx.Join("c1", game.Id);
        await hub1.JoinGame(game.Id);
        var (hub2, _) = fx.Join("c2", game.Id);
        await hub2.JoinGame(game.Id);

        var (hub3, client3) = fx.Join("c3", game.Id);
        var dto = await hub3.JoinGame(game.Id);
        Assert.Null(dto);
        Assert.NotNull(client3.LastError);
    }

    [Fact]
    public async Task MoveBroadcastsToBothPlayers()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, whiteClient) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, _) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.MakeMove(Squares.FromName("e2"), Squares.FromName("e4"), null);

        Assert.NotNull(whiteClient.LastUpdated);
        Assert.Equal("b", whiteClient.LastUpdated!.Fen.Split(' ')[1]);
        Assert.Equal(Squares.FromName("e2"), whiteClient.LastUpdated.History[^1].From);
        Assert.Equal(Squares.FromName("e4"), whiteClient.LastUpdated.History[^1].To);
        Assert.Equal("e4", whiteClient.LastUpdated.History[^1].San);
        Assert.Equal(1, whiteClient.LastUpdated.History[^1].Number);
        Assert.Equal("white", whiteClient.LastUpdated.History[^1].Side);
        Assert.Contains("GameUpdated", whiteClient.Events);
    }

    [Fact]
    public async Task IllegalMoveIsRejected()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, whiteClient) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, _) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.MakeMove(Squares.FromName("e2"), Squares.FromName("e5"), null);
        Assert.Equal("Move is not allowed.", whiteClient.LastError);

        await whiteHub.MakeMove(Squares.FromName("e7"), Squares.FromName("e5"), null);
        Assert.Equal("Move is not allowed.", whiteClient.LastError);
    }

    [Fact]
    public async Task ResignEndsGameForOpponent()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, whiteClient) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.Resign();

        Assert.NotNull(blackClient.LastEnded);
        Assert.Equal("black", blackClient.LastEnded!.Winner);
        Assert.Equal("Resignation", blackClient.LastEnded.Reason);
        Assert.Equal("ended", blackClient.LastUpdated!.Status);
        Assert.Equal("ended", whiteClient.LastUpdated!.Status);
    }

    [Fact]
    public async Task DrawOfferAndResponse()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.OfferDraw();
        Assert.Equal("white", blackClient.LastDrawOffer);

        await blackHub.RespondDraw(true);
        Assert.NotNull(blackClient.LastEnded);
        Assert.Null(blackClient.LastEnded!.Winner);
        Assert.Equal("DrawAgreement", blackClient.LastEnded.Reason);
    }

    [Fact]
    public async Task DrawDeclinedClearsOffer()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.OfferDraw();
        await blackHub.RespondDraw(false);

        Assert.Null(blackClient.LastEnded);
        Assert.Null(game.DrawOfferedBy);
        Assert.Equal("active", blackClient.LastUpdated!.Status);
    }

    [Fact]
    public async Task MoveClearsPendingDrawOffer()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, _) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await blackHub.OfferDraw();
        Assert.NotNull(game.DrawOfferedBy);
        await whiteHub.MakeMove(Squares.FromName("e2"), Squares.FromName("e4"), null);
        Assert.Null(game.DrawOfferedBy);
    }

    [Fact]
    public async Task UnknownGameReturnsError()
    {
        var fx = new HubFixture();
        var (hub, client) = fx.Join("x", "NOPE12");
        var dto = await hub.JoinGame("NOPE12");
        Assert.Null(dto);
        Assert.NotNull(client.LastError);
    }

    [Fact]
    public async Task DisconnectEndsActiveGame()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.OnDisconnectedAsync(null);

        Assert.NotNull(blackClient.LastEnded);
        Assert.Equal("black", blackClient.LastEnded!.Winner);
        Assert.Equal("OpponentLeft", blackClient.LastEnded.Reason);
        Assert.Contains("OpponentLeft", blackClient.Events);
    }

    [Fact]
    public async Task DisconnectWhileWaitingKeepsGameJoinable()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (hub1, _) = fx.Join("w", game.Id);
        await hub1.JoinGame(game.Id);
        await hub1.OnDisconnectedAsync(null);

        var (hub2, client2) = fx.Join("w2", game.Id);
        var dto = await hub2.JoinGame(game.Id);
        Assert.NotNull(dto);
        Assert.Equal("waiting", dto!.Status);
        Assert.NotNull(client2.LastUpdated);
    }

    [Fact]
    public async Task OpponentCannotMoveOnYourTurn()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await blackHub.MakeMove(Squares.FromName("e7"), Squares.FromName("e5"), null);
        Assert.Equal("Move is not allowed.", blackClient.LastError);
    }

    [Fact]
    public async Task CheckmateEndsGame()
    {
        var fx = new HubFixture();
        var game = fx.Store.Create("standard")!;

        var (whiteHub, _) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        await whiteHub.MakeMove(Squares.FromName("f2"), Squares.FromName("f3"), null);
        await blackHub.MakeMove(Squares.FromName("e7"), Squares.FromName("e5"), null);
        await whiteHub.MakeMove(Squares.FromName("g2"), Squares.FromName("g4"), null);
        await blackHub.MakeMove(Squares.FromName("d8"), Squares.FromName("h4"), null);

        Assert.NotNull(blackClient.LastEnded);
        Assert.Equal("black", blackClient.LastEnded!.Winner);
        Assert.Equal("Checkmate", blackClient.LastEnded.Reason);
        Assert.Equal("ended", blackClient.LastUpdated!.Status);
        Assert.Empty(blackClient.LastUpdated.LegalMoves);
    }
}
