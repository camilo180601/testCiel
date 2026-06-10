using TriviaGame.Domain.Enums;

namespace TriviaGame.Domain.Entities;

/// <summary>Partida de un jugador. Avanza por 5 rondas de nivel creciente.</summary>
public class Game
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string PlayerName { get; set; } = string.Empty;

    public int GameConfigurationId { get; set; }

    public GameStatus Status { get; set; } = GameStatus.InProgress;

    /// <summary>Ronda actual (1 a 5).</summary>
    public int CurrentRound { get; set; } = 1;

    /// <summary>Premio acumulado durante el concurso.</summary>
    public decimal AccumulatedPrize { get; set; }

    /// <summary>Premio con el que el jugador sale del juego (puede diferir del acumulado si pierde).</summary>
    public decimal FinalPrize { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? FinishedAt { get; set; }

    public GameConfiguration GameConfiguration { get; set; } = null!;

    public ICollection<GameRound> Rounds { get; set; } = new List<GameRound>();
}
