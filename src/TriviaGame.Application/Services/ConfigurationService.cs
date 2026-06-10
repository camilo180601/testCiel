using Microsoft.EntityFrameworkCore;
using TriviaGame.Application.Common.Exceptions;
using TriviaGame.Application.Common.Interfaces;
using TriviaGame.Application.DTOs;

namespace TriviaGame.Application.Services;

public class ConfigurationService(ITriviaDbContext db) : IConfigurationService
{
    public async Task<ConfigurationDto> GetActiveConfigurationAsync(CancellationToken ct = default)
    {
        var config = await db.GameConfigurations
            .Include(c => c.RoundPrizes)
            .FirstOrDefaultAsync(c => c.IsActive, ct)
            ?? throw new NotFoundException("No existe una configuración activa del juego.");

        return Map(config);
    }

    public async Task<ConfigurationDto> UpdateActiveConfigurationAsync(UpdateConfigurationRequest request, CancellationToken ct = default)
    {
        if (request.RoundPrizes.Count != GameService.TotalRounds)
            throw new GameRuleException($"Debe definir exactamente {GameService.TotalRounds} premios (uno por ronda).");

        var expectedRounds = Enumerable.Range(1, GameService.TotalRounds);
        if (!expectedRounds.SequenceEqual(request.RoundPrizes.Select(p => p.RoundNumber).OrderBy(n => n)))
            throw new GameRuleException("Los premios deben corresponder a las rondas 1 a 5 sin repetir.");

        if (request.RoundPrizes.Any(p => p.Prize <= 0))
            throw new GameRuleException("Todos los premios deben ser mayores que cero.");

        // El premio debe ser creciente: la quinta ronda es el premio mayor.
        var ordered = request.RoundPrizes.OrderBy(p => p.RoundNumber).Select(p => p.Prize).ToList();
        if (ordered.Zip(ordered.Skip(1), (a, b) => a < b).Any(increasing => !increasing))
            throw new GameRuleException("Los premios deben ser crecientes por ronda (la ronda 5 es el premio mayor).");

        var config = await db.GameConfigurations
            .Include(c => c.RoundPrizes)
            .FirstOrDefaultAsync(c => c.IsActive, ct)
            ?? throw new NotFoundException("No existe una configuración activa del juego.");

        config.Name = string.IsNullOrWhiteSpace(request.Name) ? config.Name : request.Name.Trim();

        foreach (var prize in request.RoundPrizes)
            config.RoundPrizes.First(p => p.RoundNumber == prize.RoundNumber).Prize = prize.Prize;

        await db.SaveChangesAsync(ct);
        return Map(config);
    }

    public async Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesAsync(CancellationToken ct = default)
        => await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DifficultyLevel)
            .Select(c => new CategorySummaryDto(
                c.Id, c.Name, c.DifficultyLevel,
                c.Questions.Count(q => q.IsActive)))
            .ToListAsync(ct);

    private static ConfigurationDto Map(Domain.Entities.GameConfiguration config)
        => new(config.Id, config.Name, config.IsActive,
            config.RoundPrizes
                .OrderBy(p => p.RoundNumber)
                .Select(p => new RoundPrizeDto(p.RoundNumber, p.Prize))
                .ToList());
}
