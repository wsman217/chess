using Chess.Engine;

namespace Chess.Models;

public sealed record HistoryMoveDto(
    int From,
    int To,
    string? Promotion,
    int Flags,
    string San,
    int Number,
    string Side)
    : MoveDto(From, To, Promotion, Flags);

public static class HistoryMoveDtoExtensions
{
    public static HistoryMoveDto ToDto(this HistoryEntry entry)
    {
        return new HistoryMoveDto(
            entry.Move.From,
            entry.Move.To,
            entry.Move.Promotion?.PromotionName(),
            (int)entry.Move.Flags,
            entry.San,
            entry.MoveNumber,
            entry.Side.ColorName());
    }
}
