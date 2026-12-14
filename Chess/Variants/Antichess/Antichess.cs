namespace Chess.Variants;

using Engine;

public sealed class Antichess : IVariant
{
    public static Antichess Instance { get; } = new();

    public string Id => "antichess";
    public string Name => "Antichess";
    public string Description => "Lose all your pieces to win. Captures are compulsory.";
    public bool RequiresSetup => false;
    public IGameSetup Setup => AntichessSetup.Instance;

    public IPieceMovement Movement { get; } =
        new StandardMovement(true, false);

    public IMoveLegality Legality { get; } = new AntichessLegality();
    public ICaptureEffect CaptureEffect => NullCaptureEffect.Instance;
    public IEndCondition EndCondition { get; } = new AntichessEndCondition();
    public IGamePhase Phase => InactivePhase.Instance;
}