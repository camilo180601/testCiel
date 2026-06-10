namespace TriviaGame.Domain.Enums;

/// <summary>Estados posibles de una ronda dentro de una partida.</summary>
public enum RoundStatus
{
    /// <summary>Ronda activa, esperando respuesta.</summary>
    Pending = 1,

    /// <summary>Respondida correctamente.</summary>
    AnsweredCorrect = 2,

    /// <summary>Respondida incorrectamente.</summary>
    AnsweredIncorrect = 3,

    /// <summary>El jugador se retiró sin responder esta ronda.</summary>
    NotAnswered = 4
}
