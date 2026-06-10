using Microsoft.AspNetCore.Mvc;
using TriviaGame.Application.DTOs;
using TriviaGame.Application.Services;

namespace TriviaGame.Web.Controllers;

[ApiController]
[Route("api/configuration")]
public class ConfigurationController(IConfigurationService configurationService) : ControllerBase
{
    /// <summary>Obtiene la configuración activa del juego (premios por ronda).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ConfigurationDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ConfigurationDto>> Get(CancellationToken ct)
        => Ok(await configurationService.GetActiveConfigurationAsync(ct));

    /// <summary>Actualiza los premios por ronda de la configuración activa.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ConfigurationDto>> Update([FromBody] UpdateConfigurationRequest request, CancellationToken ct)
        => Ok(await configurationService.UpdateActiveConfigurationAsync(request, ct));

    /// <summary>Lista las categorías con su nivel de complejidad y número de preguntas.</summary>
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<CategorySummaryDto>>> GetCategories(CancellationToken ct)
        => Ok(await configurationService.GetCategoriesAsync(ct));
}
