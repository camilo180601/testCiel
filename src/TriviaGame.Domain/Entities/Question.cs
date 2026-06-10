namespace TriviaGame.Domain.Entities;

/// <summary>Pregunta de trivia con cuatro opciones y una única respuesta válida.</summary>
public class Question
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string Text { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Category Category { get; set; } = null!;

    public ICollection<AnswerOption> Options { get; set; } = new List<AnswerOption>();
}
