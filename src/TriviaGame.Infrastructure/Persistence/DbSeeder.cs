using Microsoft.EntityFrameworkCore;
using TriviaGame.Domain.Entities;

namespace TriviaGame.Infrastructure.Persistence;

/// <summary>
/// Siembra los datos iniciales (configuración, categorías y preguntas) si la base de datos está vacía.
/// Es idempotente: si el script SQL ya pobló la base, no hace nada.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(TriviaDbContext db)
    {
        if (!await db.GameConfigurations.AnyAsync())
        {
            db.GameConfigurations.Add(new GameConfiguration
            {
                Name = "Configuración por defecto",
                IsActive = true,
                RoundPrizes =
                {
                    new RoundPrize { RoundNumber = 1, Prize = 100_000m },
                    new RoundPrize { RoundNumber = 2, Prize = 250_000m },
                    new RoundPrize { RoundNumber = 3, Prize = 500_000m },
                    new RoundPrize { RoundNumber = 4, Prize = 1_000_000m },
                    new RoundPrize { RoundNumber = 5, Prize = 5_000_000m }
                }
            });
            await db.SaveChangesAsync();
        }

        if (await db.Categories.AnyAsync())
            return;

        foreach (var (name, description, level, questions) in SeedData())
        {
            var category = new Category { Name = name, Description = description, DifficultyLevel = level };
            foreach (var (text, options, correctIndex) in questions)
            {
                var question = new Question { Text = text };
                for (var i = 0; i < options.Length; i++)
                {
                    question.Options.Add(new AnswerOption
                    {
                        Text = options[i],
                        OrderIndex = i + 1,
                        IsCorrect = i == correctIndex
                    });
                }
                category.Questions.Add(question);
            }
            db.Categories.Add(category);
        }

        await db.SaveChangesAsync();
    }

    private static IEnumerable<(string Name, string Description, int Level,
        (string Text, string[] Options, int CorrectIndex)[] Questions)> SeedData() =>
    [
        ("Conocimientos Básicos", "Preguntas de calentamiento, nivel muy fácil.", 1,
        [
            ("¿Cuántos días tiene una semana?", ["Cinco", "Seis", "Siete", "Ocho"], 2),
            ("¿De qué color es el cielo en un día despejado?", ["Verde", "Azul", "Rojo", "Amarillo"], 1),
            ("¿Cuántas patas tiene un perro?", ["Dos", "Tres", "Cuatro", "Seis"], 2),
            ("¿Cuál es el primer mes del año?", ["Diciembre", "Enero", "Febrero", "Marzo"], 1),
            ("¿Cuánto es 2 + 2?", ["Tres", "Cuatro", "Cinco", "Seis"], 1),
            ("¿Qué animal dice \"miau\"?", ["El perro", "La vaca", "El gato", "El pato"], 2)
        ]),
        ("Geografía", "Países, capitales y accidentes geográficos.", 2,
        [
            ("¿Cuál es la capital de Colombia?", ["Medellín", "Cali", "Bogotá", "Barranquilla"], 2),
            ("¿Cuál es el río más caudaloso del mundo?", ["Nilo", "Amazonas", "Misisipi", "Yangtsé"], 1),
            ("¿En qué continente está Egipto?", ["Asia", "Europa", "África", "Oceanía"], 2),
            ("¿Cuál es el océano más grande del planeta?", ["Atlántico", "Índico", "Ártico", "Pacífico"], 3),
            ("¿Cuál es la capital de Francia?", ["Lyon", "Marsella", "París", "Niza"], 2),
            ("¿Qué país europeo tiene forma de bota?", ["España", "Italia", "Portugal", "Grecia"], 1)
        ]),
        ("Historia", "Acontecimientos y personajes históricos.", 3,
        [
            ("¿En qué año llegó Cristóbal Colón a América?", ["1492", "1500", "1485", "1510"], 0),
            ("¿Quién es conocido como el Libertador de Colombia?", ["Francisco de Paula Santander", "Simón Bolívar", "Antonio Nariño", "José María Córdova"], 1),
            ("¿En qué año terminó la Segunda Guerra Mundial?", ["1943", "1944", "1945", "1946"], 2),
            ("¿Qué civilización construyó Machu Picchu?", ["Los aztecas", "Los mayas", "Los incas", "Los olmecas"], 2),
            ("¿Quién pintó la Mona Lisa?", ["Miguel Ángel", "Rafael", "Donatello", "Leonardo da Vinci"], 3),
            ("¿En qué año cayó el Muro de Berlín?", ["1987", "1989", "1991", "1993"], 1)
        ]),
        ("Ciencia y Tecnología", "Física, química, biología y computación.", 4,
        [
            ("¿Cuál es el elemento químico con símbolo \"Au\"?", ["Plata", "Aluminio", "Oro", "Argón"], 2),
            ("¿Cuál es la unidad de medida de la resistencia eléctrica?", ["Voltio", "Amperio", "Vatio", "Ohmio"], 3),
            ("¿Quién propuso la teoría de la relatividad?", ["Isaac Newton", "Albert Einstein", "Niels Bohr", "Max Planck"], 1),
            ("¿Qué molécula transporta la información genética?", ["ARN mensajero", "ADN", "Proteína", "Glucosa"], 1),
            ("¿Qué lenguaje de programación es el principal de la plataforma .NET?", ["Java", "Python", "C#", "Ruby"], 2),
            ("¿Cuál es la velocidad aproximada de la luz en el vacío?", ["150.000 km/s", "300.000 km/s", "450.000 km/s", "600.000 km/s"], 1)
        ]),
        ("Nivel Experto", "Preguntas de máxima dificultad para el premio mayor.", 5,
        [
            ("¿Cuál es el hueso más pequeño del cuerpo humano?", ["El estribo", "El martillo", "El yunque", "La falange distal"], 0),
            ("¿Quién es considerado el padre de la computación moderna?", ["Charles Babbage", "Alan Turing", "John von Neumann", "Ada Lovelace"], 1),
            ("¿Cuál es el número primo más pequeño mayor que 100?", ["101", "103", "107", "109"], 0),
            ("¿En qué categoría ganó Gabriel García Márquez el Premio Nobel en 1982?", ["Paz", "Economía", "Literatura", "Medicina"], 2),
            ("¿Cuál es la capital de Kazajistán?", ["Almaty", "Astaná", "Taskent", "Biskek"], 1),
            ("En estructuras de datos, ¿cuál funciona bajo el principio LIFO?", ["Cola (Queue)", "Lista enlazada", "Pila (Stack)", "Árbol binario"], 2)
        ])
    ];
}
