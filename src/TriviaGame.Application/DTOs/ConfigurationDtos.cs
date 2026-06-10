namespace TriviaGame.Application.DTOs;

public record RoundPrizeDto(int RoundNumber, decimal Prize);

public record ConfigurationDto(int Id, string Name, bool IsActive, IReadOnlyList<RoundPrizeDto> RoundPrizes);

public record UpdateConfigurationRequest(string Name, IReadOnlyList<RoundPrizeDto> RoundPrizes);

public record CategorySummaryDto(int Id, string Name, int DifficultyLevel, int QuestionCount);
