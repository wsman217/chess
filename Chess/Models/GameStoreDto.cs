using Chess.Engine;
using Chess.Services;
using Chess.Variants;

namespace Chess.Models;

public sealed class GameStoreDto(string id, IVariant variant, GameEngine engine)
{
    public string Id { get; } = id;
    public IVariant Variant { get; } = variant;
    public GameEngine Engine { get; } = engine;
    public object Sync { get; } = new();
    public GameStatus Status { get; set; }
    public string? WhiteConnection { get; set; }
    public string? BlackConnection { get; set; }
    public Color? DrawOfferedBy { get; set; }
    public GameResult? Result { get; set; }
    public bool WhiteSetupDone { get; set; }
    public bool BlackSetupDone { get; set; }
    public List<HistoryEntry> History { get; } = new();

    public Color? SeatOf(string? connectionId)
    {
        if (connectionId == null)
        {
            return null;
        }
        
        if (WhiteConnection == connectionId)
        {
            return Color.White;
        }
        
        if (BlackConnection == connectionId)
        {
            return Color.Black;
        }
        
        return null;
    }
}