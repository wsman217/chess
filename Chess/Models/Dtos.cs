namespace Chess.Models;

public sealed record CreateGameRequest(string Variant);

public sealed record CreateGameResponse(string Id, string Variant, string VariantName);

public sealed record VariantDto(string Id, string Name, string Description);

public record MoveDto(int From, int To, string? Promotion, int Flags);

public sealed record HistoryMoveDto(
    int From,
    int To,
    string? Promotion,
    int Flags,
    string San,
    int Number,
    string Side)
    : MoveDto(From, To, Promotion, Flags);

public sealed record ResultDto(string? Winner, string Reason);

public sealed class GameDto
{
    public required string Id { get; init; }
    public required string Variant { get; init; }
    public required string VariantName { get; init; }
    public required string Fen { get; init; }
    public required string Turn { get; init; }
    public required string Status { get; init; }
    public required int EnPassant { get; init; }
    public string? You { get; init; }
    public required bool WhitePresent { get; init; }
    public required bool BlackPresent { get; init; }
    public required List<MoveDto> LegalMoves { get; init; }
    public required List<HistoryMoveDto> History { get; init; }
    public string? DrawOfferedBy { get; init; }
    public ResultDto? Result { get; init; }
    public int? CheckSquare { get; init; }
    public bool SetupDone { get; init; }
    public bool OpponentSetupDone { get; init; }

    /// <summary>Unplaced pieces of the viewer's tray during setup, or null when the setup has no tray.</summary>
    public List<string>? Tray { get; init; }
    public int WhiteChecks { get; init; }
    public int BlackChecks { get; init; }
}