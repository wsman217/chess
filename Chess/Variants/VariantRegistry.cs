namespace Chess.Variants;

public static class VariantRegistry
{
    private static readonly IVariant[] Variants =
    {
        StandardChess.Instance,
        Chess960.Instance,
        KingOfTheHill.Instance,
        ThreeCheck.Instance,
        Antichess.Instance,
        Atomic.Instance,
        Placement.Instance,
        FogChess.Instance,
        BlindChess.Instance,
        SuperqueenChess.Instance
    };

    public static IReadOnlyList<IVariant> All => Variants;

    public static IVariant? Find(string id)
    {
        foreach (var variant in Variants)
            if (variant.Id == id)
                return variant;

        return null;
    }
}