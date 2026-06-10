namespace TriviaGame.Domain.Entities;

/// <summary>
/// Categoría que agrupa preguntas por nivel de complejidad.
/// Cada nivel (1 a 5) corresponde a una ronda del juego.
/// </summary>
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Nivel de complejidad (1 = más fácil, 5 = más difícil). Único por categoría.</summary>
    public int DifficultyLevel { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Question> Questions { get; set; } = new List<Question>();
}
