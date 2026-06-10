namespace TriviaGame.Domain.Entities;

/// <summary>
/// Configuración del juego: define los premios por ronda.
/// Solo una configuración puede estar activa a la vez.
/// </summary>
public class GameConfiguration
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RoundPrize> RoundPrizes { get; set; } = new List<RoundPrize>();
}
