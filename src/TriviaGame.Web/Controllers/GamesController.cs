using Microsoft.AspNetCore.Mvc;
using TriviaGame.Application.DTOs;
using TriviaGame.Application.Services;

namespace TriviaGame.Web.Controllers;

[ApiController]
[Route("api/games")]
public class GamesController(IGameService gameService) : ControllerBase
{
    /// <summary>Inicia una nueva partida.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(GameDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GameDto>> Start([FromBody] StartGameRequest request, CancellationToken ct)
    {
        var game = await gameService.StartGameAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = game.Id }, game);
    }

    /// <summary>Lista el historial de partidas.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GameSummaryDto>>> GetAll(CancellationToken ct)
        => Ok(await gameService.GetGamesAsync(ct));

    /// <summary>Obtiene el estado actual de una partida (incluye la pregunta de la ronda en curso).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GameDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await gameService.GetGameAsync(id, ct));

    /// <summary>Responde la pregunta de la ronda actual.</summary>
    [HttpPost("{id:guid}/answer")]
    [ProducesResponseType(typeof(AnswerResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AnswerResultDto>> Answer(Guid id, [FromBody] AnswerRequest request, CancellationToken ct)
        => Ok(await gameService.AnswerAsync(id, request, ct));

    /// <summary>Retiro voluntario: el jugador sale del juego conservando el acumulado.</summary>
    [HttpPost("{id:guid}/retire")]
    [ProducesResponseType(typeof(GameDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GameDto>> Retire(Guid id, CancellationToken ct)
        => Ok(await gameService.RetireAsync(id, ct));

    /// <summary>Fin del juego forzado: termina la partida sin acumulado.</summary>
    [HttpPost("{id:guid}/force-end")]
    [ProducesResponseType(typeof(GameDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GameDto>> ForceEnd(Guid id, CancellationToken ct)
        => Ok(await gameService.ForceEndAsync(id, ct));
}
