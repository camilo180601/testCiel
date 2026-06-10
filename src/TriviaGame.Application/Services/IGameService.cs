using TriviaGame.Application.DTOs;

namespace TriviaGame.Application.Services;

public interface IGameService
{
    /// <summary>Inicia una nueva partida y asigna la pregunta aleatoria de la ronda 1.</summary>
    Task<GameDto> StartGameAsync(StartGameRequest request, CancellationToken ct = default);

    /// <summary>Obtiene el estado actual de una partida.</summary>
    Task<GameDto> GetGameAsync(Guid gameId, CancellationToken ct = default);

    /// <summary>Lista las partidas jugadas (más recientes primero).</summary>
    Task<IReadOnlyList<GameSummaryDto>> GetGamesAsync(CancellationToken ct = default);

    /// <summary>Responde la pregunta de la ronda actual.</summary>
    Task<AnswerResultDto> AnswerAsync(Guid gameId, AnswerRequest request, CancellationToken ct = default);

    /// <summary>Retiro voluntario: el jugador sale antes de responder y conserva el acumulado.</summary>
    Task<GameDto> RetireAsync(Guid gameId, CancellationToken ct = default);

    /// <summary>Fin del juego forzado: termina la partida sin acumulado.</summary>
    Task<GameDto> ForceEndAsync(Guid gameId, CancellationToken ct = default);
}
