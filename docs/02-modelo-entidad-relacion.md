# Modelo Entidad–Relación — Trivia Game

**Prueba técnica · Ingeniero de desarrollo de software**
Camilo · Junio de 2026

---

## Cómo llegué al modelo

El modelo salió de partir el problema en dos mitades que viven a ritmos distintos:

**El catálogo** (lo que se configura antes de jugar): categorías, preguntas, opciones y los premios por ronda. Cambia poco y lo administra una persona.

**El juego** (lo que pasa cuando alguien juega): partidas y rondas. Crece todo el tiempo y no se debe poder editar — es histórico.

Esa separación explica la decisión más importante del modelo: cuando una partida juega una ronda, el premio configurado **se copia** a la fila de `GameRounds`. Si mañana el administrador duplica los premios, las partidas viejas siguen contando la historia real de lo que se jugó, no una reescrita. Lo mismo con las preguntas: nunca se borran físicamente (campo `IsActive`), porque una pregunta retirada puede estar referenciada por cientos de rondas históricas.

## Diagrama

```mermaid
erDiagram
    Categories ||--o{ Questions : "agrupa"
    Questions ||--|{ AnswerOptions : "tiene 4"
    GameConfigurations ||--|{ RoundPrizes : "define 5"
    GameConfigurations ||--o{ Games : "rige"
    Games ||--|{ GameRounds : "se juega en"
    Questions ||--o{ GameRounds : "se asigna a"
    AnswerOptions |o--o{ GameRounds : "respuesta elegida"

    Categories {
        int Id PK
        nvarchar Name
        nvarchar Description "NULL"
        int DifficultyLevel "UNIQUE, 1 a 5"
        bit IsActive
        datetime2 CreatedAt
    }

    Questions {
        int Id PK
        int CategoryId FK
        nvarchar Text
        bit IsActive
        datetime2 CreatedAt
    }

    AnswerOptions {
        int Id PK
        int QuestionId FK
        nvarchar Text
        bit IsCorrect "solo 1 por pregunta"
        int OrderIndex "1 a 4, UNIQUE por pregunta"
    }

    GameConfigurations {
        int Id PK
        nvarchar Name
        bit IsActive "solo 1 activa"
        datetime2 CreatedAt
    }

    RoundPrizes {
        int Id PK
        int GameConfigurationId FK
        int RoundNumber "1 a 5, UNIQUE por config"
        decimal Prize "mayor que 0"
    }

    Games {
        uniqueidentifier Id PK
        nvarchar PlayerName
        int GameConfigurationId FK
        int Status "1 a 5"
        int CurrentRound "1 a 5"
        decimal AccumulatedPrize
        decimal FinalPrize
        datetime2 StartedAt
        datetime2 FinishedAt "NULL"
    }

    GameRounds {
        int Id PK
        uniqueidentifier GameId FK
        int RoundNumber "1 a 5, UNIQUE por partida"
        int QuestionId FK
        decimal Prize "copiado de la config"
        int Status "1 a 4"
        int SelectedOptionId FK "NULL"
        datetime2 CreatedAt
        datetime2 AnsweredAt "NULL"
    }
```

Los tipos exactos con sus longitudes (`nvarchar(100)`, `decimal(18,2)`, etc.) están en el DDL de `db/script.sql`; en el diagrama los dejé simplificados para que se lea mejor.

## Las siete tablas, una por una

### Categories

Una categoría por nivel de complejidad, y eso lo garantiza un índice único sobre `DifficultyLevel`. Pude haber permitido varias categorías por nivel, pero el enunciado habla de "una categoría que las agrupe por nivel de complejidad" y la regla del juego es "ronda N → nivel N"; con varias categorías por nivel habría tenido que inventar otra regla para escoger entre ellas. Preferí el modelo que no necesita esa regla.

### Questions

El texto de la pregunta y a qué categoría pertenece. El enunciado exige mínimo cinco preguntas por categoría; sembré seis por categoría para que la selección aleatoria tenga de dónde escoger incluso descontando las ya usadas en la partida. Esa regla de mínimos la valida la aplicación, no la base de datos — un CHECK no puede contar filas de otra tabla.

### AnswerOptions

Cuatro opciones por pregunta, exactamente una correcta. El índice único `(QuestionId, OrderIndex)` con `OrderIndex` restringido a 1..4 garantiza el "máximo cuatro y sin duplicar posición" desde el motor. Lo que el motor no puede garantizar con constraints simples es "exactamente una correcta" — eso lo asegura la capa de aplicación y los datos semilla, y sería el candidato natural para un trigger o una constraint con función si quisiera blindarlo del todo en SQL.

### GameConfigurations y RoundPrizes

La configuración es versionable: hoy hay una sola fila activa, pero el diseño permite crear una configuración nueva y activarla sin tocar la anterior, de modo que las partidas viejas sigan apuntando a la configuración con la que realmente se jugaron. `RoundPrizes` guarda el premio de cada ronda con unicidad por `(GameConfigurationId, RoundNumber)` y un CHECK de `Prize > 0`. La regla de "premios crecientes" vive en la aplicación: expresarla en SQL exigiría comparar filas entre sí dentro de la misma configuración y no vale la complejidad.

### Games

La partida. Dos decisiones para comentar:

- **La llave es un GUID**, no un identity. Las partidas se referencian desde el navegador por URL (`/api/games/{id}`); con enteros consecutivos cualquiera podría recorrer las partidas ajenas sumando uno. Con GUID no hay nada que adivinar.
- **`AccumulatedPrize` y `FinalPrize` son columnas separadas.** Parece redundante hasta que el jugador pierde: ahí el acumulado dice "llevaba $850.000" y el premio final dice "$0". Las dos cosas son verdad y las dos valen la pena conservarse.

`Status` es un entero (1=InProgress, 2=Won, 3=Lost, 4=Retired, 5=ForcedEnd) con su CHECK correspondiente, mapeado a un enum en C#.

### GameRounds

El registro jugada a jugada: qué pregunta cayó, qué premio estaba en juego (copiado, como expliqué arriba), qué opción eligió el jugador y cómo terminó (`1=Pendiente`, `2=Correcta`, `3=Incorrecta`, `4=Sin responder` — este último cubre tanto el retiro como el fin forzado). El índice único `(GameId, RoundNumber)` hace imposible que una partida tenga dos rondas con el mismo número, así haya un bug en la aplicación o dos peticiones simultáneas.

## Integridad referencial

| Relación | Cardinalidad | Al borrar |
|---|---|---|
| Categories → Questions | 1 : N | RESTRICT |
| Questions → AnswerOptions | 1 : 4 | CASCADE |
| GameConfigurations → RoundPrizes | 1 : 5 | CASCADE |
| GameConfigurations → Games | 1 : N | RESTRICT |
| Games → GameRounds | 1 : N (máx. 5) | CASCADE |
| Questions → GameRounds | 1 : N | RESTRICT |
| AnswerOptions → GameRounds | 0..1 : N | RESTRICT |

El criterio de los borrados: **cascada solo donde el hijo no tiene sentido sin el padre** (las opciones de una pregunta, los premios de una configuración, las rondas de una partida). Todo lo demás es RESTRICT a propósito — que el motor se niegue a borrar una categoría con preguntas o una pregunta jugada me parece el comportamiento correcto; para "quitar de circulación" está `IsActive`.

## Lo que valida cada capa

Me sirvió pensarlo como tres anillos:

1. **SQL Server** (lo que nadie puede saltarse): llaves foráneas, índices únicos, CHECKs de rangos (`DifficultyLevel` 1..5, `RoundNumber` 1..5, `OrderIndex` 1..4, `Status` en rango, `Prize > 0`).
2. **La aplicación** (reglas que cruzan filas o tablas): premios crecientes, una sola opción correcta, mínimo de preguntas por categoría, no repetir pregunta dentro de una partida, transiciones de estado válidas.
3. **Los datos semilla** (el punto de partida sano): 5 categorías, 30 preguntas, 120 opciones, 1 configuración activa con sus 5 premios.

El script completo, con DDL, constraints y semilla — idempotente, se puede correr las veces que sea — está en `db/script.sql`.
