using Chess.Exceptions;

namespace Chess.Engine;

/// <summary>
/// The piece definitions a variant plays with — the alphabet its boards are
/// written in. Registration is the variant's configuration: resolving a FEN
/// symbol and walking an attack query both read from here, so swapping a
/// definition changes the whole variant's movement and notation at once.
/// </summary>
public sealed class PieceCatalog
{
    /// <summary>Every definition, in the order attack queries check them.</summary>
    public IReadOnlyList<PieceDefinition> All { get; }

    /// <param name="pieces">The variant's definitions; FEN symbols must be unique.</param>
    public PieceCatalog(IEnumerable<PieceDefinition> pieces)
    {
        All = pieces.ToArray();
        var seen = new HashSet<char>();
        foreach (var piece in All)
        {
            if (!seen.Add(char.ToLowerInvariant(piece.FenSymbol)))
            {
                throw new DuplicateFenSymbolException($"Duplicate FEN symbol '{piece.FenSymbol}' in piece catalog.");
            }
        }
    }

    /// <summary>
    /// Resolves a FEN symbol (case-insensitive) to its definition, or null when
    /// no piece in this catalog writes that symbol.
    /// </summary>
    public PieceDefinition? FindBySymbol(char symbol)
    {
        var lower = char.ToLowerInvariant(symbol);
        return All.FirstOrDefault(piece => char.ToLowerInvariant(piece.FenSymbol) == lower);
    }

    public PieceDefinition? ParsePiece(string? symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            return null;
        }
        symbol = symbol.Trim();
        return symbol.Length == 1 ? FindBySymbol(symbol[0]) : null;
    }
}
