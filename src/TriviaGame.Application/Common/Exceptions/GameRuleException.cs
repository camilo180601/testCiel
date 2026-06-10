namespace TriviaGame.Application.Common.Exceptions;

/// <summary>Se lanza cuando una operación viola las reglas del juego (ej. responder una partida finalizada).</summary>
public class GameRuleException(string message) : Exception(message);
