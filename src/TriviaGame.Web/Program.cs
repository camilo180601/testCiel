using TriviaGame.Infrastructure;
using TriviaGame.Infrastructure.Persistence;
using TriviaGame.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Trivia Game API",
        Version = "v1",
        Description = "API del concurso de preguntas: 5 rondas de nivel creciente, premios acumulados y retiro voluntario."
    });
});
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Crea la base de datos si no existe y siembra los datos iniciales.
// Si la BD ya fue creada con el script SQL (entregable db/script.sql) esto no tiene efecto.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TriviaDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
