using Microsoft.EntityFrameworkCore;
using TriviaGame.Application.Common.Exceptions;
using TriviaGame.Application.Common.Interfaces;
using TriviaGame.Application.DTOs;
using TriviaGame.Domain.Entities;
using TriviaGame.Domain.Enums;

namespace TriviaGame.Application.Services;

public class GameService(ITriviaDbContext db) : IGameService
{
    public const int TotalRounds = 5;

    public async Task<GameDto> StartGameAsync(StartGameRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.PlayerName))
            throw new GameRuleException("El nombre del jugador es obligatorio.");

        var configuration = await db.GameConfigurations
            .Include(c => c.RoundPrizes)
            .FirstOrDefaultAsync(c => c.IsActive, ct)
            ?? throw new GameRuleException("No existe una configuración activa del juego. Configure los premios antes de iniciar.");

        if (configuration.RoundPrizes.Count != TotalRounds)
            throw new GameRuleException($"La configuración activa debe definir premios para las {TotalRounds} rondas.");

        var game = new Game
        {
            PlayerName = request.PlayerName.Trim(),
            GameConfigurationId = configuration.Id
        };

        db.Games.Add(game);
        await CreateRoundAsync(game, roundNumber: 1, configuration, ct);
        await db.SaveChangesAsync(ct);

        return await BuildGameDtoAsync(game.Id, ct);
    }

    public async Task<GameDto> GetGameAsync(Guid gameId, CancellationToken ct = default)
        => await BuildGameDtoAsync(gameId, ct);

    public async Task<IReadOnlyList<GameSummaryDto>> GetGamesAsync(CancellationToken ct = default)
        => await db.Games
            .OrderByDescending(g => g.StartedAt)
            .Select(g => new GameSummaryDto(
                g.Id, g.PlayerName, g.Status.ToString(), g.CurrentRound,
                g.FinalPrize, g.StartedAt, g.FinishedAt))
            .ToListAsync(ct);

    public async Task<AnswerResultDto> AnswerAsync(Guid gameId, AnswerRequest request, CancellationToken ct = default)
    {
        var game = await LoadGameAsync(gameId, ct);
        EnsureInProgress(game);

        var round = CurrentPendingRound(game);
        var option = round.Question.Options.FirstOrDefault(o => o.Id == request.OptionId)
            ?? throw new GameRuleException("La opción seleccionada no pertenece a la pregunta de la ronda actual.");

        var correctOption = round.Question.Options.First(o => o.IsCorrect);

        round.SelectedOptionId = option.Id;
        round.AnsweredAt = DateTime.UtcNow;

        if (option.IsCorrect)
        {
            round.Status = RoundStatus.AnsweredCorrect;
            game.AccumulatedPrize += round.Prize;

            if (round.RoundNumber == TotalRounds)
            {
                // Ganador de la ronda final: se lleva todo el acumulado (premio mayor).
                game.Status = GameStatus.Won;
                game.FinalPrize = game.AccumulatedPrize;
                game.FinishedAt = DateTime.UtcNow;
            }
            else
            {
                game.CurrentRound = round.RoundNumber + 1;
                var configuration = await db.GameConfigurations
                    .Include(c => c.RoundPrizes)
                    .FirstAsync(c => c.Id == game.GameConfigurationId, ct);
                await CreateRoundAsync(game, game.CurrentRound, configuration, ct);
            }
        }
        else
        {
            // Respuesta incorrecta: sale del juego sin el acumulado.
            round.Status = RoundStatus.AnsweredIncorrect;
            game.Status = GameStatus.Lost;
            game.FinalPrize = 0;
            game.FinishedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);

        var dto = await BuildGameDtoAsync(game.Id, ct);
        return new AnswerResultDto(
            option.IsCorrect, correctOption.Id, game.Status.ToString(),
            game.AccumulatedPrize, game.FinalPrize, dto);
    }

    public async Task<GameDto> RetireAsync(Guid gameId, CancellationToken ct = default)
    {
        var game = await LoadGameAsync(gameId, ct);
        EnsureInProgress(game);

        // Retiro voluntario antes de responder: conserva el acumulado.
        CurrentPendingRound(game).Status = RoundStatus.NotAnswered;
        game.Status = GameStatus.Retired;
        game.FinalPrize = game.AccumulatedPrize;
        game.FinishedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return await BuildGameDtoAsync(game.Id, ct);
    }

    public async Task<GameDto> ForceEndAsync(Guid gameId, CancellationToken ct = default)
    {
        var game = await LoadGameAsync(gameId, ct);
        EnsureInProgress(game);

        // Terminación forzada (administrador/sistema): no conserva el acumulado.
        CurrentPendingRound(game).Status = RoundStatus.NotAnswered;
        game.Status = GameStatus.ForcedEnd;
        game.FinalPrize = 0;
        game.FinishedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return await BuildGameDtoAsync(game.Id, ct);
    }

    private async Task CreateRoundAsync(Game game, int roundNumber, GameConfiguration configuration, CancellationToken ct)
    {
        var usedQuestionIds = game.Rounds.Select(r => r.QuestionId).ToList();

        // Pregunta aleatoria de la categoría cuyo nivel de complejidad corresponde a la ronda.
        var question = await db.Questions
            .Where(q => q.IsActive
                        && q.Category.IsActive
                        && q.Category.DifficultyLevel == roundNumber
                        && !usedQuestionIds.Contains(q.Id))
            .OrderBy(_ => Guid.NewGuid())
            .FirstOrDefaultAsync(ct)
            ?? throw new GameRuleException($"No hay preguntas disponibles para el nivel {roundNumber}.");

        var prize = configuration.RoundPrizes.First(p => p.RoundNumber == roundNumber).Prize;

        game.Rounds.Add(new GameRound
        {
            GameId = game.Id,
            RoundNumber = roundNumber,
            QuestionId = question.Id,
            Prize = prize
        });
    }

    private async Task<Game> LoadGameAsync(Guid gameId, CancellationToken ct)
        => await db.Games
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Question)
                    .ThenInclude(q => q.Options)
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Question.Category)
            .FirstOrDefaultAsync(g => g.Id == gameId, ct)
            ?? throw new NotFoundException($"No existe la partida {gameId}.");

    private static void EnsureInProgress(Game game)
    {
        if (game.Status != GameStatus.InProgress)
            throw new GameRuleException($"La partida ya finalizó con estado {game.Status}.");
    }

    private static GameRound CurrentPendingRound(Game game)
        => game.Rounds.FirstOrDefault(r => r.RoundNumber == game.CurrentRound && r.Status == RoundStatus.Pending)
            ?? throw new GameRuleException("La partida no tiene una ronda pendiente.");

    private async Task<GameDto> BuildGameDtoAsync(Guid gameId, CancellationToken ct)
    {
        var game = await LoadGameAsync(gameId, ct);

        QuestionDto? currentQuestion = null;
        decimal? currentRoundPrize = null;

        if (game.Status == GameStatus.InProgress)
        {
            var round = game.Rounds.First(r => r.RoundNumber == game.CurrentRound);
            currentRoundPrize = round.Prize;
            currentQuestion = new QuestionDto(
                round.Question.Id,
                round.Question.Text,
                round.Question.Category.Name,
                round.Question.Options
                    .OrderBy(o => o.OrderIndex)
                    .Select(o => new OptionDto(o.Id, o.Text, o.OrderIndex))
                    .ToList());
        }

        var history = game.Rounds
            .Where(r => r.Status != RoundStatus.Pending)
            .OrderBy(r => r.RoundNumber)
            .Select(r => new RoundHistoryDto(r.RoundNumber, r.Prize, r.Status.ToString()))
            .ToList();

        return new GameDto(
            game.Id, game.PlayerName, game.Status.ToString(),
            game.CurrentRound, TotalRounds,
            game.AccumulatedPrize, game.FinalPrize,
            currentRoundPrize, currentQuestion,
            game.StartedAt, game.FinishedAt, history);
    }
}
