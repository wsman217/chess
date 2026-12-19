namespace Chess.Engine;

// TODO this should probably be pulled out into an interface so each variation can add their own end conditions.
//  Should be a few standard like Checkmate, Stalemate, FiftyMove, Resignation, DrawAgreement, and OpponentLeft.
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
