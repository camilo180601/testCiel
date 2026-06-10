# Trivia Game — Prueba Técnica Ingeniero de Desarrollo de Software

Concurso de preguntas tipo "¿Quién quiere ser millonario?": el jugador avanza por **5 rondas de nivel de complejidad creciente**, acumula premios por cada acierto y en la quinta ronda juega por el **premio mayor**. Puede **retirarse antes de responder** y conservar el acumulado; si responde mal, **pierde todo**.

## Entregables de la prueba

Toda la documentación está en la carpeta [docs/](docs/), en doble formato: **Markdown** (para leer en el repositorio) y **PDF** (en [docs/pdf/](docs/pdf/), con los diagramas renderizados).

| # | Entregable | Markdown | PDF |
|---|---|---|---|
| 1 | Documentación de Casos de Uso | [docs/01-casos-de-uso.md](docs/01-casos-de-uso.md) | [docs/pdf/01-casos-de-uso.pdf](docs/pdf/01-casos-de-uso.pdf) |
| 2 | Documentación de Entidad–Relación | [docs/02-modelo-entidad-relacion.md](docs/02-modelo-entidad-relacion.md) | [docs/pdf/02-modelo-entidad-relacion.pdf](docs/pdf/02-modelo-entidad-relacion.pdf) |
| 3 | Documentación de la Arquitectura de la solución | [docs/03-arquitectura.md](docs/03-arquitectura.md) | [docs/pdf/03-arquitectura.pdf](docs/pdf/03-arquitectura.pdf) |
| 4 | Base de datos (script DDL + datos semilla) | [db/script.sql](db/script.sql) | — |
| 5 | Código fuente de las funcionalidades | [src/](src/) (aplicación) y [tests/](tests/) (pruebas) | — |
| 6 | Documentación de instalación y configuración | [docs/04-instalacion-configuracion.md](docs/04-instalacion-configuracion.md) | [docs/pdf/04-instalacion-configuracion.pdf](docs/pdf/04-instalacion-configuracion.pdf) |

**Qué contiene cada documento:**

- **Casos de uso** — actores, los 9 casos de uso (configurar, iniciar, responder, subir de nivel, acumular, retiro, ganar, fin forzado, historial), las decisiones tomadas sobre los puntos abiertos del enunciado y la máquina de estados de la partida.
- **Entidad–Relación** — diagrama ER de las 7 tablas, el razonamiento detrás del modelo, integridad referencial y qué regla valida cada capa (SQL, aplicación, semilla).
- **Arquitectura** — la estructura en capas (Clean Architecture), el diseño de la API REST, el flujo de una jugada paso a paso, las decisiones con sus porqués y la estrategia de pruebas.
- **Instalación y configuración** — guía completa probada en macOS: .NET 8, SQL Server en Docker, ejecución del script, cadena de conexión, pruebas y solución de problemas.

## Stack

| Componente | Tecnología |
|---|---|
| Backend | .NET 8 (C#), ASP.NET Core Web API |
| ORM | Entity Framework Core 8 |
| Base de datos | SQL Server 2022 (Docker) |
| Frontend | SPA Vanilla JS servida desde `wwwroot` |
| Documentación API | Swagger / OpenAPI |
| Pruebas | xUnit (16 pruebas unitarias) |

## Inicio rápido

```bash
# 1. Levantar SQL Server
docker run -d --name sqlserver-trivia -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=TriviaGame2026!" -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest

# 2. Crear la base de datos (script entregable)
docker cp db/script.sql sqlserver-trivia:/tmp/script.sql
docker exec sqlserver-trivia /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'TriviaGame2026!' -C -i /tmp/script.sql

# 3. Ejecutar la aplicación
dotnet run --project src/TriviaGame.Web
```

- **Juego:** http://localhost:5080
- **API (Swagger):** http://localhost:5080/swagger

> Si falta algún requisito (.NET, Docker) o algo falla, la guía paso a paso con solución de problemas está en [docs/04-instalacion-configuracion.md](docs/04-instalacion-configuracion.md).

## Estructura del repositorio

```
techTest/
├── TriviaGame.sln                     # Solución .NET (5 proyectos)
├── src/
│   ├── TriviaGame.Domain/             # Entidades y enums del juego (sin dependencias)
│   ├── TriviaGame.Application/        # Reglas del juego: GameService, ConfigurationService, DTOs
│   ├── TriviaGame.Infrastructure/     # EF Core: TriviaDbContext, DbSeeder
│   └── TriviaGame.Web/                # API REST (controllers) + frontend (wwwroot/)
│       ├── Controllers/               # GamesController, ConfigurationController
│       ├── Middleware/                # Manejo centralizado de errores
│       └── wwwroot/                   # index.html, css/, js/ — la interfaz del juego
├── tests/
│   └── TriviaGame.Tests/              # 16 pruebas unitarias (xUnit + EF InMemory)
├── db/
│   └── script.sql                     # Script de BD: DDL + semilla (idempotente)
└── docs/
    ├── 01-casos-de-uso.md             # Entregable 1
    ├── 02-modelo-entidad-relacion.md  # Entregable 2
    ├── 03-arquitectura.md             # Entregable 3
    ├── 04-instalacion-configuracion.md# Entregable 6
    └── pdf/                           # Los mismos 4 documentos en PDF
```

## Funcionalidades implementadas

Las siete funcionalidades que pide el enunciado:

| Funcionalidad | Cómo se usa |
|---|---|
| Configurar el juego | `PUT /api/configuration` o el bloque "⚙️ Configurar" de la pantalla inicial |
| Iniciar el juego | `POST /api/games` o botón "Iniciar juego" |
| Responder a la pregunta | `POST /api/games/{id}/answer` o clic en una opción |
| Aumentar de nivel | Automático tras cada acierto (rondas 1→5) |
| Acumular premio | Automático: cada acierto suma el premio de la ronda |
| Finalizar el juego | Retiro voluntario (`/retire`, conserva acumulado) o ganar la ronda 5 |
| Fin del juego forzado | `POST /api/games/{id}/force-end` (sin acumulado) |

## Compilar y probar

```bash
dotnet build   # compila los 5 proyectos
dotnet test    # 16 pruebas — no requieren SQL Server (EF InMemory)
```

## Datos semilla

5 categorías (una por nivel de complejidad) × 6 preguntas × 4 opciones = 30 preguntas y 120 opciones, más la configuración de premios por defecto: $100.000 / $250.000 / $500.000 / $1.000.000 / $5.000.000 (ronda 5 = premio mayor; total si gana: $6.850.000).
