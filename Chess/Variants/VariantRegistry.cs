using Chess.Variants.Blind;
using Chess.Variants.Fog;
using Chess.Variants.PlacementChess;
using Chess.Variants.Standard;
using Chess.Variants.Superqueen;

namespace Chess.Variants;

public static class VariantRegistry
{
    private static readonly IVariant[] Variants =
    [
        StandardChess.Instance,
        Chess960.Chess960.Instance,
        KingOfTheHill.KingOfTheHill.Instance,
        ThreeCheck.ThreeCheck.Instance,
        Antichess.Antichess.Instance,
        Atomic.Atomic.Instance,
        Placement.Instance,
        FogChess.Instance,
        BlindChess.Instance,
        SuperqueenChess.Instance
    ];

    public static IReadOnlyList<IVariant> All => Variants;

    public static IVariant? Find(string id)
    {
        return Variants.FirstOrDefault(variant => variant.Id == id);
    }
}
