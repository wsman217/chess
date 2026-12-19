using Chess.Models;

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

public sealed class GameStore
{
    private const string IdAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly Dictionary<string, Game> _games = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _connections = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    public Game? Create(string variantId)
    {
        var variant = VariantRegistry.Find(variantId);
        return variant == null ? null : Create(variant);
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
            return !_connections.TryGetValue(connectionId, out var gameId) ? null : _games.GetValueOrDefault(gameId);
        }
    }

    public List<Game> GamesWithSeat(string connectionId)
    {
        lock (_gate)
        {
            var result = new List<Game>();
            foreach (var game in _games.Values)
            {
                // Seat fields are written under the game's own lock, so read them
                // under it too; taking game.Sync inside _gate is safe because no
                // path holds game.Sync while entering the store.
                lock (game.Sync)
                {
                    if (game.SeatOf(connectionId) != null)
                    {
                        result.Add(game);
                    }
                }
            }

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
        {
            buffer[i] = IdAlphabet[Random.Shared.Next(IdAlphabet.Length)];
        }
        return new string(buffer);
    }
}
