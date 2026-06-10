# Casos de Uso — Trivia Game

**Prueba técnica · Ingeniero de desarrollo de software**
Camilo · Junio de 2026

---

## Cómo leí el enunciado

Antes de escribir una línea de código me senté a desarmar el enunciado, porque aunque el juego es conocido (es básicamente "¿Quién quiere ser millonario?" en pequeño), hay varios puntos donde el documento deja decisiones abiertas y preferí dejarlas por escrito en lugar de asumirlas en silencio:

- **"Fin del juego forzado"** aparece como funcionalidad pero el enunciado no dice quién lo dispara ni qué pasa con el premio. Lo interpreté como una terminación administrativa (un operador del concurso, o el propio sistema ante una irregularidad) y decidí que el jugador **no** conserva el acumulado: si lo conservara, sería indistinguible del retiro voluntario y no tendría razón de existir como funcionalidad aparte.
- **El retiro voluntario** ocurre "antes de responder a la pregunta". Eso significa que el jugador ya está viendo la pregunta cuando decide retirarse; la dejo registrada como "sin responder" en el histórico de la ronda.
- **"Aumentar de nivel" y "acumular premio"** los modelé como efectos de responder correctamente, no como acciones que alguien invoca. Me parece importante esa distinción: si fueran operaciones independientes de la API, cualquiera podría subirse de nivel o sumarse premios a punta de peticiones HTTP.
- El enunciado pide que cada categoría agrupe preguntas "por nivel de complejidad" y que las rondas suban de nivel. De ahí salió la regla central del diseño: **una categoría por nivel (1 a 5), y la ronda N toma su pregunta de la categoría de nivel N**.

## Actores

| Actor | Qué hace |
|---|---|
| **Jugador** | Inicia partidas, responde preguntas y decide en cada ronda si sigue o se retira con lo acumulado. |
| **Administrador** | Configura los premios de cada ronda y puede forzar la terminación de una partida. |

El "sistema" hace de tercer actor implícito: elige las preguntas al azar, valida respuestas y mueve los estados. No lo listé como actor formal porque nunca inicia un caso de uso por sí solo en esta versión (si hubiera un timeout por inactividad, ahí sí lo sería).

## Mapa general

```mermaid
flowchart LR
    J((Jugador))
    A((Administrador))

    subgraph Trivia Game
        CU1[CU-01 Configurar el juego]
        CU2[CU-02 Iniciar el juego]
        CU3[CU-03 Responder a la pregunta]
        CU4[CU-04 Aumentar de nivel]
        CU5[CU-05 Acumular premio]
        CU6[CU-06 Retiro voluntario]
        CU7[CU-07 Ganar la ronda final]
        CU8[CU-08 Fin del juego forzado]
        CU9[CU-09 Consultar historial]
    end

    A --> CU1
    A --> CU8
    J --> CU2
    J --> CU3
    J --> CU6
    J --> CU9
    CU3 -.incluye.-> CU4
    CU3 -.incluye.-> CU5
    CU3 -.extiende.-> CU7
```

---

## CU-01 — Configurar el juego

**Actor:** Administrador · **Endpoint:** `PUT /api/configuration`

El administrador consulta la configuración vigente, ajusta el premio de cada una de las cinco rondas y guarda. La configuración rige las partidas que se inicien de ahí en adelante; las partidas ya jugadas no se ven afectadas (el premio de cada ronda queda copiado en la partida al momento de jugarla, justamente para esto).

Reglas que el sistema hace cumplir:

1. Deben venir exactamente cinco premios, uno por ronda, sin repetir ronda.
2. Todos mayores que cero.
3. **Crecientes**: el premio de la ronda 5 tiene que ser el mayor. Esta regla no está literal en el enunciado, pero "siendo en la quinta ronda el premio mayor" la implica, y preferí que la base de datos no pudiera quedar en un estado que contradiga el juego.

Si algo de esto falla, la API responde `422` con el mensaje del problema concreto y no guarda nada.

---

## CU-02 — Iniciar el juego

**Actor:** Jugador · **Endpoint:** `POST /api/games`

El jugador da su nombre y arranca. El sistema crea la partida en ronda 1 con acumulado en cero, saca **una pregunta al azar** de la categoría de nivel 1 y se la presenta con sus cuatro opciones. La respuesta correcta nunca viaja al navegador — eso se valida del lado del servidor cuando el jugador responde.

**Precondiciones:** que exista una configuración activa con los cinco premios, y que haya preguntas activas en la categoría del nivel. Si alguna falta, la partida no se crea y el error lo dice explícitamente (`422`).

**Puede fallar si:** el nombre viene vacío, no hay configuración activa, o el banco de preguntas del nivel está agotado.

---

## CU-03 — Responder a la pregunta

**Actor:** Jugador · **Endpoint:** `POST /api/games/{id}/answer`

Este es el corazón del juego y donde se concentran las reglas:

1. El jugador elige una de las cuatro opciones.
2. El sistema verifica que la partida siga en curso y que la opción pertenezca de verdad a la pregunta de la ronda actual (no vale mandar el id de una opción de otra pregunta).
3. **Si acertó:** la ronda queda marcada como correcta y el premio de la ronda se suma al acumulado (CU-05). Si estaba en una ronda de la 1 a la 4, sube de nivel (CU-04): se crea la siguiente ronda con una pregunta al azar del nivel siguiente, cuidando no repetir preguntas dentro de la misma partida. Si estaba en la ronda 5, ganó el premio mayor (CU-07).
4. **Si falló:** la partida termina como perdida y el jugador sale **sin el acumulado** que llevaba — premio final cero. En la respuesta se le informa cuál era la opción correcta, que es lo mínimo que uno espera como jugador.

Intentar responder una partida ya terminada, o con una opción ajena, devuelve `422` sin tocar nada.

---

## CU-04 — Aumentar de nivel *(incluido en CU-03)*

No es un endpoint: es lo que pasa automáticamente tras cada acierto. La correspondencia ronda ↔ nivel ↔ categoría con los datos semilla queda así:

| Ronda | Categoría | Para que se hagan una idea |
|---|---|---|
| 1 | Conocimientos Básicos | "¿Cuánto es 2 + 2?" |
| 2 | Geografía | "¿Cuál es la capital de Colombia?" |
| 3 | Historia | "¿En qué año cayó el Muro de Berlín?" |
| 4 | Ciencia y Tecnología | "¿Cuál es la unidad de la resistencia eléctrica?" |
| 5 | Nivel Experto | "¿Cuál es el hueso más pequeño del cuerpo humano?" |

---

## CU-05 — Acumular premio *(incluido en CU-03)*

Cada acierto suma el premio de la ronda al acumulado. El detalle importante del enunciado: **el acumulado vive dentro del concurso**. No es plata del jugador todavía; solo se convierte en premio final si se retira a tiempo o si gana la ronda 5. Por eso en el modelo separé `AccumulatedPrize` (lo que lleva) de `FinalPrize` (con lo que efectivamente sale).

---

## CU-06 — Retiro voluntario

**Actor:** Jugador · **Endpoint:** `POST /api/games/{id}/retire`

El jugador está viendo la pregunta, no las tiene todas consigo, y decide irse con lo que lleva. La partida queda en estado `Retired`, el premio final es igual al acumulado y la ronda pendiente queda registrada como no respondida. Solo aplica mientras la partida está en curso — retirarse dos veces, o después de perder, devuelve `422`.

---

## CU-07 — Ganar la ronda final *(extiende CU-03)*

Acertar la pregunta de la ronda 5 cierra la partida en estado `Won` con el acumulado completo: con la configuración por defecto son $6.850.000 (la suma de los premios de las cinco rondas).

---

## CU-08 — Fin del juego forzado

**Actor:** Administrador · **Endpoint:** `POST /api/games/{id}/force-end`

Termina una partida en curso de manera unilateral: estado `ForcedEnd`, premio final cero, ronda pendiente marcada como no respondida y fecha de finalización registrada. Como expliqué arriba, decidí que no conserva acumulado para que tenga un significado distinto al retiro.

---

## CU-09 — Consultar historial

**Actores:** Jugador y Administrador · **Endpoints:** `GET /api/games`, `GET /api/games/{id}`

Lista de partidas (jugador, estado, premio final, fechas) y detalle de una partida con el resultado ronda por ronda. La pantalla inicial del frontend lo usa para mostrar las últimas partidas.

---

## Estados de una partida

Todo lo anterior se resume en esta máquina de estados — cuatro formas de salir de `InProgress` y ninguna forma de volver:

```mermaid
stateDiagram-v2
    [*] --> InProgress : Iniciar juego
    InProgress --> InProgress : Acierto en rondas 1 a 4
    InProgress --> Won : Acierto en ronda 5 — premio final = acumulado
    InProgress --> Lost : Respuesta incorrecta — premio final = 0
    InProgress --> Retired : Retiro voluntario — premio final = acumulado
    InProgress --> ForcedEnd : Fin forzado — premio final = 0
    Won --> [*]
    Lost --> [*]
    Retired --> [*]
    ForcedEnd --> [*]
```
