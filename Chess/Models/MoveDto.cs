using Chess.Engine;

namespace Chess.Models;

public record MoveDto(int From, int To, string? Promotion, int Flags);

public static class MoveDtoExtensions
{
    public static MoveDto ToDto(this Move move)
    {
        return new MoveDto(move.From, move.To, move.Promotion?.PromotionName(), (int)move.Flags);
    }
}
