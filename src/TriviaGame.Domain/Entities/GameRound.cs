using TriviaGame.Domain.Enums;

namespace TriviaGame.Domain.Entities;

/// <summary>Ronda jugada dentro de una partida: pregunta asignada, premio en juego y resultado.</summary>
public class GameRound
{
    public int Id { get; set; }

    public Guid GameId { get; set; }

    /// <summary>Número de ronda (1 a 5), equivale al nivel de complejidad de la categoría.</summary>
    public int RoundNumber { get; set; }

    public int QuestionId { get; set; }

    /// <summary>Premio en juego en esta ronda (copiado de la configuración al momento de jugar).</summary>
    public decimal Prize { get; set; }

    public RoundStatus Status { get; set; } = RoundStatus.Pending;

    public int? SelectedOptionId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? AnsweredAt { get; set; }

    public Game Game { get; set; } = null!;

    public Question Question { get; set; } = null!;

    public AnswerOption? SelectedOption { get; set; }
}
