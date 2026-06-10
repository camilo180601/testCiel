using Microsoft.EntityFrameworkCore;
using TriviaGame.Domain.Entities;

namespace TriviaGame.Application.Common.Interfaces;

/// <summary>Abstracción del contexto de datos para desacoplar la capa de aplicación de la infraestructura.</summary>
public interface ITriviaDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Question> Questions { get; }
    DbSet<AnswerOption> AnswerOptions { get; }
    DbSet<GameConfiguration> GameConfigurations { get; }
    DbSet<RoundPrize> RoundPrizes { get; }
    DbSet<Game> Games { get; }
    DbSet<GameRound> GameRounds { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
