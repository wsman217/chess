namespace Chess.Engine;

public enum GameResultReason
{
    Checkmate,
    Stalemate,
    NoPieces,
    FiftyMove,
    KingExploded,
    KingOnHill,
    ThreeChecks,
    Resignation,
    DrawAgreement,
    OpponentLeft
}

public sealed record GameResult(GameResultReason Reason, Color? Winner)
{
    public bool IsDraw => Winner is null;

    public static GameResult Win(Color winner, GameResultReason reason)
    {
        return new GameResult(reason, winner);
    }

    public static GameResult Draw(GameResultReason reason)
    {
        return new GameResult(reason, null);
    }
}