using Microsoft.EntityFrameworkCore;
using TriviaGame.Application.Common.Exceptions;
using TriviaGame.Application.DTOs;
using TriviaGame.Application.Services;
using TriviaGame.Domain.Entities;
using TriviaGame.Domain.Enums;
using TriviaGame.Infrastructure.Persistence;

namespace TriviaGame.Tests;

public class GameServiceTests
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

    private static async Task<int> CorrectOptionIdAsync(TriviaDbContext ctx, Guid gameId)
    {
        var round = await ctx.GameRounds
            .Include(r => r.Question).ThenInclude(q => q.Options)
            .Where(r => r.GameId == gameId && r.Status == RoundStatus.Pending)
            .OrderByDescending(r => r.RoundNumber)
            .FirstAsync();
        return round.Question.Options.First(o => o.IsCorrect).Id;
    }

    private static async Task<int> IncorrectOptionIdAsync(TriviaDbContext ctx, Guid gameId)
    {
        var round = await ctx.GameRounds
            .Include(r => r.Question).ThenInclude(q => q.Options)
            .Where(r => r.GameId == gameId && r.Status == RoundStatus.Pending)
            .OrderByDescending(r => r.RoundNumber)
            .FirstAsync();
        return round.Question.Options.First(o => !o.IsCorrect).Id;
    }

    [Fact]
    public async Task StartGame_CreatesGameInRoundOne_WithLevelOneQuestion()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);

        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        Assert.Equal("InProgress", game.Status);
        Assert.Equal(1, game.CurrentRound);
        Assert.Equal(0, game.AccumulatedPrize);
        Assert.NotNull(game.CurrentQuestion);
        Assert.Equal(4, game.CurrentQuestion!.Options.Count);

        var round = await ctx.GameRounds.Include(r => r.Question.Category).FirstAsync(r => r.GameId == game.Id);
        Assert.Equal(1, round.Question.Category.DifficultyLevel);
    }

    [Fact]
    public async Task StartGame_WithoutPlayerName_Throws()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);

        await Assert.ThrowsAsync<GameRuleException>(
            () => service.StartGameAsync(new StartGameRequest("  ")));
    }

    [Fact]
    public async Task Answer_Correct_AccumulatesPrizeAndAdvancesRound()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        var result = await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));

        Assert.True(result.IsCorrect);
        Assert.Equal("InProgress", result.GameStatus);
        Assert.Equal(100_000m, result.AccumulatedPrize);
        Assert.Equal(2, result.Game.CurrentRound);
    }

    [Fact]
    public async Task Answer_Incorrect_LosesAccumulatedPrize()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        // Gana la ronda 1 y falla la ronda 2: el premio final debe ser 0.
        await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));
        var result = await service.AnswerAsync(game.Id, new AnswerRequest(await IncorrectOptionIdAsync(ctx, game.Id)));

        Assert.False(result.IsCorrect);
        Assert.Equal("Lost", result.GameStatus);
        Assert.Equal(0m, result.FinalPrize);
    }

    [Fact]
    public async Task Answer_FiveCorrectAnswers_WinsGrandPrize()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        AnswerResultDto result = null!;
        for (var round = 1; round <= 5; round++)
            result = await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));

        Assert.Equal("Won", result.GameStatus);
        // 100.000 + 250.000 + 500.000 + 1.000.000 + 5.000.000
        Assert.Equal(6_850_000m, result.FinalPrize);
    }

    [Fact]
    public async Task Retire_KeepsAccumulatedPrize()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));
        await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));
        var retired = await service.RetireAsync(game.Id);

        Assert.Equal("Retired", retired.Status);
        Assert.Equal(350_000m, retired.FinalPrize); // 100.000 + 250.000
    }

    [Fact]
    public async Task ForceEnd_TerminatesWithoutPrize()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));
        var forced = await service.ForceEndAsync(game.Id);

        Assert.Equal("ForcedEnd", forced.Status);
        Assert.Equal(0m, forced.FinalPrize);
    }

    [Fact]
    public async Task Answer_OnFinishedGame_Throws()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));
        var correctId = await CorrectOptionIdAsync(ctx, game.Id);
        await service.RetireAsync(game.Id);

        await Assert.ThrowsAsync<GameRuleException>(
            () => service.AnswerAsync(game.Id, new AnswerRequest(correctId)));
    }

    [Fact]
    public async Task Answer_WithOptionFromAnotherQuestion_Throws()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        var currentQuestionId = (await ctx.GameRounds.FirstAsync(r => r.GameId == game.Id)).QuestionId;
        var foreignOption = await ctx.AnswerOptions.FirstAsync(o => o.QuestionId != currentQuestionId);

        await Assert.ThrowsAsync<GameRuleException>(
            () => service.AnswerAsync(game.Id, new AnswerRequest(foreignOption.Id)));
    }

    [Fact]
    public async Task Rounds_DoNotRepeatQuestions_WithinSameGame()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        for (var round = 1; round <= 4; round++)
            await service.AnswerAsync(game.Id, new AnswerRequest(await CorrectOptionIdAsync(ctx, game.Id)));

        var questionIds = await ctx.GameRounds
            .Where(r => r.GameId == game.Id)
            .Select(r => r.QuestionId)
            .ToListAsync();

        Assert.Equal(questionIds.Count, questionIds.Distinct().Count());
    }

    [Fact]
    public async Task RoundPrizes_MatchActiveConfiguration()
    {
        using var ctx = CreateContext();
        var service = new GameService(ctx);
        var game = await service.StartGameAsync(new StartGameRequest("Camilo"));

        Assert.Equal(100_000m, game.CurrentRoundPrize);
    }
}
