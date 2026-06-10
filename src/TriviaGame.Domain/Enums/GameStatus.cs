namespace TriviaGame.Domain.Enums;

/// <summary>Estados posibles de una partida.</summary>
public enum GameStatus
{
    /// <summary>Partida en curso, esperando respuesta del jugador.</summary>
    InProgress = 1,

    /// <summary>El jugador respondió correctamente la ronda final y ganó el premio mayor.</summary>
    Won = 2,

    /// <summary>El jugador respondió incorrectamente y perdió el acumulado.</summary>
    Lost = 3,

    /// <summary>El jugador se retiró voluntariamente antes de responder y conserva el acumulado.</summary>
    Retired = 4,

    /// <summary>La partida fue terminada de manera forzada (administrador/sistema). No conserva acumulado.</summary>
    ForcedEnd = 5
}
