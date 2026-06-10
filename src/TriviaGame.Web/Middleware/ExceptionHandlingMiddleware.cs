using System.Net;
using System.Text.Json;
using TriviaGame.Application.Common.Exceptions;

namespace TriviaGame.Web.Middleware;

/// <summary>Traduce las excepciones de dominio/aplicación a respuestas HTTP con formato JSON consistente.</summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            var (status, message) = ex switch
            {
                NotFoundException => (HttpStatusCode.NotFound, ex.Message),
                GameRuleException => (HttpStatusCode.UnprocessableEntity, ex.Message),
                _ => (HttpStatusCode.InternalServerError, "Ocurrió un error inesperado.")
            };

            if (status == HttpStatusCode.InternalServerError)
                logger.LogError(ex, "Error no controlado en {Path}", context.Request.Path);

            context.Response.StatusCode = (int)status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message }));
        }
    }
}
