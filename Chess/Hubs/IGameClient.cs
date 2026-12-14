namespace Chess.Hubs;

using Models;

public interface IGameClient
{
    Task GameUpdated(GameDto dto);

    Task OpponentJoined(GameDto dto);

    Task OpponentLeft();

    Task DrawOffered(string by);

    Task GameEnded(ResultDto result);

    Task Error(string message);
}