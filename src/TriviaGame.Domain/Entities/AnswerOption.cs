namespace TriviaGame.Domain.Entities;

/// <summary>Opción de respuesta de una pregunta. Cada pregunta tiene 4 opciones y solo una correcta.</summary>
public class AnswerOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    /// <summary>Orden de presentación (1 a 4).</summary>
    public int OrderIndex { get; set; }

    public Question Question { get; set; } = null!;
}
