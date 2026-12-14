namespace Chess.Services;

using Engine;
using Variants;

public enum GameStatus
{
    Waiting,
    Setup,
    Active,
    Ended
}

public sealed class Game
{
    public string Id { get; }
    public IVariant Variant { get; }
    public GameEngine Engine { get; }
    public object Sync { get; } = new();
    public GameStatus Status { get; set; }
    public string? WhiteConnection { get; set; }
    public string? BlackConnection { get; set; }
    public Color? DrawOfferedBy { get; set; }
    public GameResult? Result { get; set; }
    public bool WhiteSetupDone { get; set; }
    public bool BlackSetupDone { get; set; }
    public List<HistoryEntry> History { get; } = new();

    public Game(string id, IVariant variant, GameEngine engine)
    {
        Id = id;
        Variant = variant;
        Engine = engine;
    }

    public Color? SeatOf(string? connectionId)
    {
        if (connectionId == null)
            return null;
        if (WhiteConnection == connectionId)
            return Color.White;
        if (BlackConnection == connectionId)
            return Color.Black;
        return null;
    }
}

public sealed class GameStore
{
    private const string IdAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly Dictionary<string, Game> _games = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _connections = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public Game? Create(string variantId)
    {
        var variant = VariantRegistry.Find(variantId);
        if (variant == null)
            return null;

        return Create(variant);
    }

    public Game Create(IVariant variant)
    {
        lock (_gate)
        {
            string id;
            do
            {
                id = NewId();
            } while (_games.ContainsKey(id));

            var game = new Game(id, variant, GameEngine.Create(variant));
            _games[id] = game;
            return game;
        }
    }

    public Game? Find(string id)
    {
        lock (_gate)
        {
            return _games.GetValueOrDefault(id);
        }
    }

    public void Associate(string connectionId, string gameId)
    {
        lock (_gate)
        {
            _connections[connectionId] = gameId;
        }
    }

    public Game? ForConnection(string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue(connectionId, out var gameId))
                return null;
            return _games.GetValueOrDefault(gameId);
        }
    }

    public List<Game> GamesWithSeat(string connectionId)
    {
        lock (_gate)
        {
            var result = new List<Game>();
            foreach (var game in _games.Values)
                if (game.SeatOf(connectionId) != null)
                    result.Add(game);

            return result;
        }
    }

    public void Disassociate(string connectionId)
    {
        lock (_gate)
        {
            _connections.Remove(connectionId);
        }
    }

    private static string NewId()
    {
        Span<char> buffer = stackalloc char[6];
        for (var i = 0; i < buffer.Length; i++)
            buffer[i] = IdAlphabet[Random.Shared.Next(IdAlphabet.Length)];
        return new string(buffer);
    }
}