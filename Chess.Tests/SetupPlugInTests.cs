namespace Chess.Tests;

using Chess.Engine;
using Chess.Hubs;
using Chess.Models;
using Chess.Services;
using Chess.Variants;

public class SetupPlugInTests
{
    // A setup style the engine has never heard of: the only legal action is
    // dealing your king onto your home square, finishing is allowed the moment
    // that has happened, and a viewer may see nothing but that square. The hub
    // and snapshot take every decision below from these rules alone.
    private sealed class PlugInSetupRules : ISetupRules
    {
        private readonly HashSet<Color> _dealt = [];

        public bool Completed { get; private set; }

        public IReadOnlyList<Move> Generate(GameState state, Color seat) => [];

        public bool TryApply(GameState state, Color seat, Move move)
        {
            var home = Home(seat);
            if (!move.IsPlacement || move.From >= 0 || move.To != home)
                return false;
            if (move.Promotion is not { } def || def is not IRoyal)
                return false;
            if (!state.Board[home].IsEmpty)
                return false;
            state.RecordSet(home, new Piece(seat, def));
            _dealt.Add(seat);
            return true;
        }

        public string? NotReadyReason(GameState state, Color seat)
        {
            return _dealt.Contains(seat) ? null : "Deal your king first.";
        }

        public IReadOnlyList<PieceDefinition>? Tray(GameState state, Color seat)
        {
            return _dealt.Contains(seat) ? [] : [state.Pieces.FindBySymbol('k')!];
        }

        public bool RevealsSquare(Color viewer, int square)
        {
            return square == Home(viewer);
        }

        public void OnSetupComplete(GameState state)
        {
            Completed = true;
        }

        private static int Home(Color seat)
        {
            return seat == Color.White ? Squares.FromName("e1") : Squares.FromName("e8");
        }
    }

    private sealed class PlugInVariant : IVariant
    {
        public string Id => "plugin-test";
        public string Name => "Plug-In Test";
        public string Description => "A variant wired only through ISetupRules.";
        public bool RequiresSetup => true;
        public ISetupRules SetupRules { get; } = new PlugInSetupRules();
        public IGameSetup Setup => PlacementSetup.Instance;
        public PieceCatalog Pieces => StandardPieces.Catalog;
        public IPieceMovement Movement { get; } = new StandardMovement();
        public IMoveLegality Legality => new KingSafetyLegality();
        public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
        public IEndCondition EndCondition { get; } = new StandardEndCondition();
        public IGamePhase Phase => InactivePhase.Instance;
    }

    private sealed class PlugInFixture
    {
        public GameStore Store { get; } = new();
        public Dictionary<string, IGameClient> Registry { get; } = new(StringComparer.Ordinal);

        public (GameHub hub, RecordingClient client) Join(string connectionId, Game game)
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
    public async Task HubAndSnapshotDriveSetupThroughTheVariantsRules()
    {
        var fx = new PlugInFixture();
        var variant = new PlugInVariant();
        var rules = (PlugInSetupRules)variant.SetupRules;
        var game = fx.Store.Create(variant);

        var (whiteHub, white) = fx.Join("w", game);
        await whiteHub.JoinGame(game.Id);
        var (blackHub, black) = fx.Join("b", game);
        await blackHub.JoinGame(game.Id);

        Assert.Equal("setup", white.LastUpdated!.Status);
        Assert.Empty(white.LastUpdated.LegalMoves);
        Assert.Equal("k", Assert.Single(white.LastUpdated.Tray!));

        // The tray rules would accept this pawn onto the player's own half;
        // only the plug-in's own action is legal here.
        await whiteHub.PlacePiece(Squares.FromName("e2"), "p");
        Assert.Equal("Move is not allowed.", white.LastError);
        Assert.Equal("k", Assert.Single(white.LastUpdated.Tray!));

        await whiteHub.PlacePiece(Squares.FromName("e1"), "k");
        Assert.Empty(white.LastUpdated.Tray!);
        Assert.Equal("8/8/8/8/8/8/8/4K3", white.LastUpdated.Fen.Split(' ')[0]);
        Assert.Equal("8/8/8/8/8/8/8/8", black.LastUpdated!.Fen.Split(' ')[0]);
        Assert.Equal("8/8/8/8/8/8/8/8",
            GameSnapshot.Build(game, null).Fen.Split(' ')[0]);

        await whiteHub.FinishSetup();
        Assert.True(white.LastUpdated.SetupDone);
        Assert.False(black.LastUpdated.SetupDone);

        await blackHub.FinishSetup();
        Assert.Equal("Deal your king first.", black.LastError);
        Assert.Equal("setup", black.LastUpdated.Status);

        await blackHub.PlacePiece(Squares.FromName("e8"), "k");
        Assert.Equal("4k3/8/8/8/8/8/8/8", black.LastUpdated.Fen.Split(' ')[0]);
        await blackHub.FinishSetup();

        Assert.Equal("active", white.LastUpdated.Status);
        Assert.Equal("active", black.LastUpdated.Status);
        Assert.True(rules.Completed);
        Assert.Null(white.LastUpdated.Tray);
        Assert.NotEmpty(white.LastUpdated.LegalMoves);
        Assert.Empty(white.LastUpdated.History);
    }
}
