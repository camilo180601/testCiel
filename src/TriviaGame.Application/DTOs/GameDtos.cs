namespace TriviaGame.Application.DTOs;

public record StartGameRequest(string PlayerName);

public record AnswerRequest(int OptionId);

/// <summary>Opción de respuesta expuesta al jugador. Nunca revela cuál es la correcta.</summary>
public record OptionDto(int Id, string Text, int OrderIndex);

/// <summary>Pregunta activa de la ronda, sin información de la respuesta correcta.</summary>
public record QuestionDto(int Id, string Text, string CategoryName, IReadOnlyList<OptionDto> Options);

/// <summary>Estado completo de la partida que ve el jugador.</summary>
public record GameDto(
    Guid Id,
    string PlayerName,
    string Status,
    int CurrentRound,
    int TotalRounds,
    decimal AccumulatedPrize,
    decimal FinalPrize,
    decimal? CurrentRoundPrize,
    QuestionDto? CurrentQuestion,
    DateTime StartedAt,
    DateTime? FinishedAt,
    IReadOnlyList<RoundHistoryDto> History);

/// <summary>Resultado de responder una pregunta.</summary>
public record AnswerResultDto(
    bool IsCorrect,
    int CorrectOptionId,
    string GameStatus,
    decimal AccumulatedPrize,
    decimal FinalPrize,
    GameDto Game);

/// <summary>Resumen de una ronda ya jugada (histórico de la partida).</summary>
public record RoundHistoryDto(int RoundNumber, decimal Prize, string Status);

/// <summary>Resumen de partida para listados.</summary>
public record GameSummaryDto(
    Guid Id,
    string PlayerName,
    string Status,
    int CurrentRound,
    decimal FinalPrize,
    DateTime StartedAt,
    DateTime? FinishedAt);
