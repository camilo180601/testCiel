namespace TriviaGame.Domain.Entities;

/// <summary>Premio asignado a cada ronda dentro de una configuración del juego.</summary>
public class RoundPrize
{
    public int Id { get; set; }

    public int GameConfigurationId { get; set; }

    /// <summary>Número de ronda (1 a 5).</summary>
    public int RoundNumber { get; set; }

    public decimal Prize { get; set; }

    public GameConfiguration GameConfiguration { get; set; } = null!;
}
