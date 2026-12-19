using Chess.Variants.Fog;
using Chess.Variants.Standard;

namespace Chess.Tests;

using Engine;
using Hubs;
using Models;
using Services;

public class FogTests
{
    private sealed class FogFixture
    {
        public GameStore Store { get; } = new();
        private Dictionary<string, IGameClient> Registry { get; } = new(StringComparer.Ordinal);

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

    private static GameStoreDto FogGame(string fen)
    {
        var engine = new GameEngine(FogChess.Instance, Fen.Parse(fen, FogChess.Instance.Pieces));
        return new GameStoreDto("FOG001", FogChess.Instance, engine)
        {
            Status = GameStatus.Active,
            WhiteConnection = "w",
            BlackConnection = "b",
        };
    }

    private static void Play(GameStoreDto game, string from, string to)
    {
        var move = new Move(Squares.FromName(from), Squares.FromName(to));
        var mover = game.Engine.State.SideToMove;
        var moveNumber = game.Engine.State.FullMoveNumber;
        Assert.True(
            game.Engine.TryMakeMove(move, out var applied, out var san),
            $"Expected legal move {from}-{to}");
        game.History.Add(new HistoryEntry(applied, san, mover, moveNumber));
    }

    [Fact]
    public void Fog_VisionCoversOwnPiecesAndAttackedSquares()
    {
        var state = Fen.Parse(Fen.StandardPosition);
        var fog = FogView.Instance;

        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("a1")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("b3")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("c3")));
        Assert.False(fog.IsVisible(state, Color.White, Squares.FromName("e4")));
        Assert.False(fog.IsVisible(state, Color.White, Squares.FromName("h5")));

        Assert.True(fog.IsVisible(state, Color.Black, Squares.FromName("b6")));
        Assert.True(fog.IsVisible(state, Color.Black, Squares.FromName("e7")));
        Assert.False(fog.IsVisible(state, Color.Black, Squares.FromName("e5")));
        Assert.False(fog.IsVisible(state, Color.Black, Squares.FromName("a4")));
    }

    [Fact]
    public void Fog_SliderVisionStopsAtFirstBlocker()
    {
        var state = Fen.Parse("7k/8/8/8/5r2/8/8/2B1K3 w - - 0 1");
        var fog = FogView.Instance;

        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("c1")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("d2")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("e3")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("f4")));
        Assert.True(fog.IsVisible(state, Color.White, Squares.FromName("b2")));

        Assert.False(fog.IsVisible(state, Color.White, Squares.FromName("g5")));
        Assert.False(fog.IsVisible(state, Color.White, Squares.FromName("h6")));
        Assert.False(fog.IsVisible(state, Color.White, Squares.FromName("h8")));
    }

    [Fact]
    public void Fog_FenMasksSquaresOutsideVision()
    {
        var game = FogGame(Fen.StandardPosition);

        var white = GameSnapshot.Build(game, "w");
        Assert.Equal(
            "????????/????????/????????/????????/????????/8/PPPPPPPP/RNBQKBNR w - - 0 1",
            white.Fen);

        var black = GameSnapshot.Build(game, "b");
        Assert.Equal(
            "rnbqkbnr/pppppppp/8/????????/????????/????????/????????/???????? w - - 0 1",
            black.Fen);
    }

    [Fact]
    public void Fog_SpectatorSeesNothing()
    {
        var game = FogGame(Fen.StandardPosition);
        Play(game, "e2", "e4");

        var spectator = GameSnapshot.Build(game, null);
        Assert.Equal(
            "????????/????????/????????/????????/????????/????????/????????/???????? b - - 0 1",
            spectator.Fen);
        Assert.Empty(spectator.History);
        Assert.Empty(spectator.LegalMoves);
        Assert.Equal(-1, spectator.EnPassant);
        Assert.Null(spectator.You);
    }

    [Fact]
    public void Fog_HistoryShowsOnlyOwnMoves()
    {
        var game = FogGame(Fen.StandardPosition);
        Play(game, "e2", "e4");
        Play(game, "d7", "d5");
        Play(game, "e4", "d5");

        var white = GameSnapshot.Build(game, "w");
        Assert.Equal(2, white.History.Count);
        Assert.Equal(Squares.FromName("e2"), white.History[0].From);
        Assert.Equal(Squares.FromName("e4"), white.History[1].From);
        Assert.Equal("e4", white.History[0].San);
        Assert.Equal("exd5", white.History[1].San);
        Assert.Equal(2, white.History[1].Number);

        var black = GameSnapshot.Build(game, "b");
        Assert.Single(black.History);
        Assert.Equal(Squares.FromName("d7"), black.History[0].From);
        Assert.Equal("d5", black.History[0].San);
        Assert.Equal(1, black.History[0].Number);
        Assert.Equal("black", black.History[0].Side);

        Assert.Empty(GameSnapshot.Build(game, null).History);
    }

    [Fact]
    public void Fog_EnPassantIsHiddenWhileThePusherStaysInvisible()
    {
        var game = FogGame(Fen.StandardPosition);
        Play(game, "e2", "e4");
        Play(game, "a7", "a6");
        Play(game, "e4", "e5");
        Play(game, "d7", "d5");

        var white = GameSnapshot.Build(game, "w");
        var black = GameSnapshot.Build(game, "b");

        Assert.Equal(-1, white.EnPassant);
        Assert.Equal(Squares.FromName("d6"), black.EnPassant);
        Assert.DoesNotContain(white.LegalMoves, move => move.To == Squares.FromName("d6"));

        var whiteRows = white.Fen.Split(' ')[0].Split('/');
        Assert.Equal("p??1?1??", whiteRows[2]);
        Assert.DoesNotContain("p", whiteRows[3]);

        var blackRows = black.Fen.Split(' ')[0].Split('/');
        Assert.Equal("?1?p?1??", blackRows[3]);
    }

    [Fact]
    public void Fog_LegalMovesOnlyReachThePlayerWhoseTurnItIs()
    {
        var game = FogGame(Fen.StandardPosition);

        Assert.NotEmpty(GameSnapshot.Build(game, "w").LegalMoves);
        Assert.Empty(GameSnapshot.Build(game, "b").LegalMoves);
        Assert.Empty(GameSnapshot.Build(game, null).LegalMoves);

        Play(game, "e2", "e4");

        Assert.Empty(GameSnapshot.Build(game, "w").LegalMoves);
        Assert.NotEmpty(GameSnapshot.Build(game, "b").LegalMoves);
    }

    [Fact]
    public async Task Fog_HubDeliversMaskedViewsToEachPlayer()
    {
        var fx = new FogFixture();
        var game = fx.Store.Create("fog")!;
        var (whiteHub, whiteClient) = fx.Join("w", game.Id);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, blackClient) = fx.Join("b", game.Id);
        await blackHub.JoinGame(game.Id);

        Assert.Equal("active", whiteClient.LastUpdated!.Status);
        Assert.Equal("????????", whiteClient.LastUpdated.Fen.Split(' ')[0].Split('/')[0]);
        Assert.Equal("????????", blackClient.LastUpdated!.Fen.Split(' ')[0].Split('/')[7]);
        Assert.Equal("RNBQKBNR", whiteClient.LastUpdated.Fen.Split(' ')[0].Split('/')[7]);
        Assert.Equal("rnbqkbnr", blackClient.LastUpdated.Fen.Split(' ')[0].Split('/')[0]);
    }

    [Fact]
    public void Fog_CheckSquareIsHiddenFromSpectators()
    {
        var game = FogGame("4k3/8/8/8/8/8/8/4R1K1 b - - 0 1");

        Assert.Equal(Squares.FromName("e8"), GameSnapshot.Build(game, "b").CheckSquare);
        Assert.Equal(Squares.FromName("e8"), GameSnapshot.Build(game, "w").CheckSquare);
        Assert.Null(GameSnapshot.Build(game, null).CheckSquare);
    }

    [Fact]
    public void OpenVariantsStillExposeEverything()
    {
        var engine = new GameEngine(StandardChess.Instance, Fen.Parse(Fen.StandardPosition));
        var game = new GameStoreDto("STD001", StandardChess.Instance, engine)
        {
            Status = GameStatus.Active,
            WhiteConnection = "w",
            BlackConnection = "b",
        };
        Play(game, "e2", "e4");

        var spectator = GameSnapshot.Build(game, null);
        Assert.Equal(Fen.Generate(engine.State), spectator.Fen);
        Assert.Single(spectator.History);
        Assert.NotEmpty(spectator.LegalMoves);
        Assert.Equal(Squares.FromName("e3"), spectator.EnPassant);
    }
}
