using TriviaGame.Application.DTOs;

namespace TriviaGame.Application.Services;

public interface IConfigurationService
{
    /// <summary>Obtiene la configuración activa del juego (premios por ronda).</summary>
    Task<ConfigurationDto> GetActiveConfigurationAsync(CancellationToken ct = default);

    /// <summary>Actualiza la configuración activa (nombre y premios por ronda).</summary>
    Task<ConfigurationDto> UpdateActiveConfigurationAsync(UpdateConfigurationRequest request, CancellationToken ct = default);

    /// <summary>Lista las categorías con su nivel y cantidad de preguntas disponibles.</summary>
    Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesAsync(CancellationToken ct = default);
}
