using Microsoft.EntityFrameworkCore;
using TriviaGame.Application.Common.Exceptions;
using TriviaGame.Application.DTOs;
using TriviaGame.Application.Services;
using TriviaGame.Infrastructure.Persistence;

namespace TriviaGame.Tests;

public class ConfigurationServiceTests
{
    private static TriviaDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TriviaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var ctx = new TriviaDbContext(options);
        DbSeeder.SeedAsync(ctx).GetAwaiter().GetResult();
        return ctx;
    }

    [Fact]
    public async Task GetActiveConfiguration_ReturnsFiveAscendingPrizes()
    {
        using var ctx = CreateContext();
        var service = new ConfigurationService(ctx);

        var config = await service.GetActiveConfigurationAsync();

        Assert.True(config.IsActive);
        Assert.Equal(5, config.RoundPrizes.Count);
        Assert.Equal(config.RoundPrizes.OrderBy(p => p.Prize).Select(p => p.RoundNumber),
                     config.RoundPrizes.OrderBy(p => p.RoundNumber).Select(p => p.RoundNumber));
    }

    [Fact]
    public async Task UpdateConfiguration_PersistsNewPrizes()
    {
        using var ctx = CreateContext();
        var service = new ConfigurationService(ctx);

        var updated = await service.UpdateActiveConfigurationAsync(new UpdateConfigurationRequest(
            "Premios dobles",
            [new(1, 200_000m), new(2, 500_000m), new(3, 1_000_000m), new(4, 2_000_000m), new(5, 10_000_000m)]));

        Assert.Equal("Premios dobles", updated.Name);
        Assert.Equal(10_000_000m, updated.RoundPrizes.Single(p => p.RoundNumber == 5).Prize);
    }

    [Fact]
    public async Task UpdateConfiguration_NonIncreasingPrizes_Throws()
    {
        using var ctx = CreateContext();
        var service = new ConfigurationService(ctx);

        await Assert.ThrowsAsync<GameRuleException>(() =>
            service.UpdateActiveConfigurationAsync(new UpdateConfigurationRequest(
                "Inválida",
                [new(1, 500_000m), new(2, 100_000m), new(3, 1_000_000m), new(4, 2_000_000m), new(5, 5_000_000m)])));
    }

    [Fact]
    public async Task UpdateConfiguration_MissingRound_Throws()
    {
        using var ctx = CreateContext();
        var service = new ConfigurationService(ctx);

        await Assert.ThrowsAsync<GameRuleException>(() =>
            service.UpdateActiveConfigurationAsync(new UpdateConfigurationRequest(
                "Inválida",
                [new(1, 100_000m), new(2, 200_000m), new(3, 300_000m), new(4, 400_000m)])));
    }

    [Fact]
    public async Task GetCategories_ReturnsFiveLevels_WithAtLeastFiveQuestionsEach()
    {
        using var ctx = CreateContext();
        var service = new ConfigurationService(ctx);

        var categories = await service.GetCategoriesAsync();

        Assert.Equal(5, categories.Count);
        Assert.Equal([1, 2, 3, 4, 5], categories.Select(c => c.DifficultyLevel).Order());
        Assert.All(categories, c => Assert.True(c.QuestionCount >= 5));
    }
}
