namespace Chess.Controllers;

using Models;
using Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/games")]
public sealed class GamesController : ControllerBase
{
    private readonly GameStore _store;

    public GamesController(GameStore store)
    {
        _store = store;
    }

    [HttpPost]
    public ActionResult<CreateGameResponse> Create(CreateGameRequest request)
    {
        var game = _store.Create(request.Variant);
        if (game == null)
            return NotFound(new { error = "Unknown variant." });
        return Ok(new CreateGameResponse(game.Id, game.Variant.Id, game.Variant.Name));
    }

    [HttpGet("{id}")]
    public ActionResult<GameDto> Get(string id)
    {
        var game = _store.Find(id);
        if (game == null)
            return NotFound(new { error = "Game not found." });
        lock (game.Sync)
        {
            return Ok(GameSnapshot.Build(game, null));
        }
    }
}