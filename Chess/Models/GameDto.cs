namespace Chess.Models;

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

    public List<string>? Tray { get; init; }

    public int WhiteChecks { get; init; }
    public int BlackChecks { get; init; }
}
