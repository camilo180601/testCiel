# Arquitectura de la Solución — Trivia Game

**Prueba técnica · Ingeniero de desarrollo de software**
Camilo · Junio de 2026

---

## El principio que ordenó todo lo demás

Si tuviera que resumir la arquitectura en una frase sería esta: **el juego completo vive en el servidor, y el cliente solo ve lo que un concursante vería**. La pregunta que viaja al navegador no trae marcada la respuesta correcta; el acumulado, el nivel y los estados solo cambian como consecuencia de responder, nunca porque un cliente lo pida directamente. Abrir las herramientas de desarrollador del navegador no le sirve de nada a un tramposo: ahí no hay nada que no se vea en pantalla.

De ese principio sale el diseño de la API (pocas operaciones, todas con significado de negocio) y la separación en capas (las reglas del concurso concentradas en un solo lugar, probadas con tests, sin enterarse de HTTP ni de SQL Server).

## Estructura de la solución

Cuatro proyectos más uno de pruebas, con las dependencias apuntando siempre hacia el dominio:

```
TriviaGame.sln
├── src/
│   ├── TriviaGame.Domain          → entidades y enums. Cero dependencias.
│   ├── TriviaGame.Application     → las reglas del juego. Depende solo de Domain.
│   ├── TriviaGame.Infrastructure  → EF Core + SQL Server. Implementa lo que Application define.
│   └── TriviaGame.Web             → API REST + frontend. Compone todo.
└── tests/
    └── TriviaGame.Tests           → 16 pruebas de la lógica de negocio.
```

¿Es mucho proyecto para un juego de trivia? Para el tamaño actual, sí. Lo hice así de todas formas por dos razones: la prueba pide demostrar criterio arquitectónico, y la separación se paga sola en el primer test — `GameService` se prueba contra una base en memoria sin levantar SQL Server, gracias a que depende de la interfaz `ITriviaDbContext` y no del contexto concreto.

```mermaid
flowchart TB
    subgraph Cliente
        UI["SPA — wwwroot<br/>(HTML + CSS + JS sin frameworks)"]
        SW["Swagger UI"]
    end

    subgraph "TriviaGame.Web"
        MW[ExceptionHandlingMiddleware]
        C1[GamesController]
        C2[ConfigurationController]
    end

    subgraph "TriviaGame.Application"
        S1[GameService]
        S2[ConfigurationService]
        I1[ITriviaDbContext]
    end

    subgraph "TriviaGame.Domain"
        E1["Game, GameRound, Question,<br/>Category, AnswerOption..."]
    end

    subgraph "TriviaGame.Infrastructure"
        DB1[TriviaDbContext — EF Core 8]
        DB2[DbSeeder]
    end

    SQL[("SQL Server 2022<br/>en Docker")]

    UI & SW -->|HTTP/JSON| MW
    MW --> C1 & C2
    C1 --> S1
    C2 --> S2
    S1 & S2 --> I1
    S1 & S2 --> E1
    DB1 -.implementa.-> I1
    DB1 --> SQL
    DB2 --> DB1
```

## Qué hace cada capa

**Domain** son las siete entidades del modelo y los dos enums de estado. POCOs puros: nada de atributos de EF, nada de lógica de persistencia. Es la capa que podría copiar a otro proyecto sin arrastrar nada.

**Application** es donde está el juego de verdad. `GameService` resuelve iniciar partida, escoger pregunta al azar del nivel que toca (excluyendo las ya jugadas en esa partida), validar y resolver respuestas, acumular premios, subir de nivel, retiro, fin forzado y la victoria de la ronda 5. `ConfigurationService` maneja los premios con sus validaciones. Los DTOs son `records` inmutables, y hay un detalle deliberado en su diseño: `QuestionDto` no tiene ningún campo que indique cuál opción es correcta — la fuga de información se previene por construcción, no por disciplina.

Las violaciones de reglas se expresan con dos excepciones propias: `NotFoundException` (eso no existe) y `GameRuleException` (eso va contra el juego). Tiparlas permite que la capa web las traduzca a HTTP sin que la lógica sepa qué es un código de estado.

**Infrastructure** implementa `ITriviaDbContext` con EF Core 8 sobre SQL Server: mapeos, índices únicos, precisión de decimales, conversión de enums. Incluye `DbSeeder`, que puebla la base solo si está vacía — convive sin conflicto con el script SQL entregable, porque ambos caminos son idempotentes y convergen al mismo estado.

**Web** tiene controladores deliberadamente delgados (reciben, delegan, devuelven; cualquier `if` de negocio ahí sería un defecto), un middleware de excepciones, Swagger para explorar la API, y el frontend como archivos estáticos. Elegí JavaScript sin frameworks para el cliente a propósito: para tres pantallas, React habría sido más herramienta que problema, y así el evaluador puede leer todo el cliente en un solo archivo.

## La API

| Método | Ruta | Qué hace |
|---|---|---|
| `GET` | `/api/configuration` | Premios por ronda vigentes |
| `PUT` | `/api/configuration` | Configurar el juego |
| `GET` | `/api/configuration/categories` | Categorías con nivel y nº de preguntas |
| `POST` | `/api/games` | Iniciar el juego |
| `GET` | `/api/games` | Historial de partidas |
| `GET` | `/api/games/{id}` | Estado de la partida + pregunta en curso |
| `POST` | `/api/games/{id}/answer` | Responder a la pregunta |
| `POST` | `/api/games/{id}/retire` | Retirarse con el acumulado |
| `POST` | `/api/games/{id}/force-end` | Fin del juego forzado |

Nótese lo que **no** está: no hay `PUT /api/games/{id}/level` ni `POST /api/games/{id}/prize`. "Aumentar de nivel" y "acumular premio" son funcionalidades del enunciado, pero exponerlas como endpoints habría sido entregarle el control del juego al cliente. Son efectos de `answer`, y la única manera de ganar premios es respondiendo bien.

Los errores salen siempre con el mismo formato `{ "error": "mensaje" }`: `404` si el recurso no existe, `422` si la jugada viola las reglas, `500` genérico (con el detalle solo en el log del servidor) para lo inesperado.

## Una respuesta, paso a paso

```mermaid
sequenceDiagram
    participant J as Jugador (navegador)
    participant API as GamesController
    participant GS as GameService
    participant DB as SQL Server

    J->>API: POST /api/games/{id}/answer { optionId }
    API->>GS: AnswerAsync(id, optionId)
    GS->>DB: cargar partida, ronda actual y opciones
    GS->>GS: ¿partida en curso? ¿la opción es de esta pregunta?
    alt acierto
        GS->>GS: acumulado += premio de la ronda
        alt rondas 1 a 4
            GS->>DB: crear ronda siguiente con pregunta aleatoria del nivel +1
        else ronda 5
            GS->>GS: Won — premio final = acumulado
        end
    else fallo
        GS->>GS: Lost — premio final = 0
    end
    GS->>DB: SaveChanges
    GS-->>API: resultado (incluye cuál era la correcta)
    API-->>J: 200 OK
```

La selección aleatoria se resuelve en el motor con `ORDER BY NEWID()` filtrando las preguntas ya usadas en la partida. Con bancos de preguntas enormes habría que cambiar la estrategia (es un escaneo con sort), pero para el volumen de un banco de trivia es la solución simple y correcta.

## Decisiones y sus porqués

- **El premio se copia a la ronda al jugarla.** Cambiar la configuración no reescribe la historia. Es el mismo patrón de congelar el precio en una línea de pedido.
- **GUID como id de partida.** El id viaja en la URL del navegador; con enteros secuenciales las partidas ajenas se adivinan sumando uno.
- **Enums persistidos como `int` + CHECK en SQL.** Legible en C#, compacto en la base, y el rango queda validado en los dos lados.
- **Script SQL idempotente + seeder de respaldo.** El entregable formal es el script, pero si alguien arranca la aplicación contra un servidor vacío, igual le funciona. Dos caminos, el mismo estado final.
- **Sin patrón Repository encima de EF.** `ITriviaDbContext` ya es la abstracción que necesito para probar; un repositorio por entidad habría sido capa por deporte.

## Pruebas

Las 16 pruebas de xUnit cubren lo que me daría miedo romper en un refactor: la partida ganadora completa con su premio mayor exacto, que perder deja el premio final en cero aunque hubiera acumulado, que el retiro sí lo conserva, el fin forzado, que las preguntas no se repiten dentro de una partida, que no se puede responder una partida terminada ni con una opción de otra pregunta, y las validaciones de configuración (premios faltantes, no crecientes). Corren contra EF InMemory en milisegundos, sin Docker ni SQL Server.

## Lo que haría con más tiempo

En orden de prioridad real: autenticación con roles (hoy el endpoint de configuración y el de fin forzado están abiertos — inaceptable fuera de una prueba técnica), CRUD de administración del banco de preguntas, migraciones de EF en lugar de script + `EnsureCreated` para evolucionar el esquema con la aplicación en producción, y un token de concurrencia (`rowversion`) en `Games` por si la misma partida llegara a abrirse en dos pestañas.
