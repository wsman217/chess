namespace Chess.Engine.Pieces;

/// <summary>
/// The six standard piece definitions and the catalog they form. Field order
/// matters: the pawn's promotion targets are built from the pieces declared
/// above it, and the catalog from everything.
/// </summary>
public static class StandardPieces
{
    public static KingDefinition King { get; } = new();

    public static QueenDefinition Queen { get; } = new();

    public static RookDefinition Rook { get; } = new();

    public static BishopDefinition Bishop { get; } = new();

    public static KnightDefinition Knight { get; } = new();

    public static PawnDefinition Pawn { get; } = new([Queen, Rook, Bishop, Knight]);

    public static PieceCatalog Catalog { get; } = new([Pawn, Knight, Bishop, Rook, Queen, King]);
}
