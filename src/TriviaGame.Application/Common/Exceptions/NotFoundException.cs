namespace TriviaGame.Application.Common.Exceptions;

/// <summary>Se lanza cuando un recurso solicitado no existe.</summary>
public class NotFoundException(string message) : Exception(message);
