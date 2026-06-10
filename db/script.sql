/* ============================================================================
   TRIVIA GAME - Script de creación de base de datos y datos semilla
   Prueba técnica - Ingeniero de desarrollo de software
   Motor: SQL Server 2019+
   ----------------------------------------------------------------------------
   Contenido:
     1. Creación de la base de datos TriviaGame
     2. Tablas: Categories, Questions, AnswerOptions, GameConfigurations,
                RoundPrizes, Games, GameRounds
     3. Datos semilla: configuración de premios, 5 categorías (niveles 1 a 5)
        y 30 preguntas (6 por categoría) con 4 opciones cada una.
   ============================================================================ */

IF DB_ID('TriviaGame') IS NULL
    CREATE DATABASE TriviaGame;
GO

USE TriviaGame;
GO

/* ============================== 1. TABLAS ================================= */

-- Categorías: agrupan preguntas por nivel de complejidad (1 = ronda 1 ... 5 = ronda final)
IF OBJECT_ID('dbo.Categories') IS NULL
BEGIN
    CREATE TABLE dbo.Categories (
        Id              INT IDENTITY(1,1)  NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        Name            NVARCHAR(100)      NOT NULL,
        Description     NVARCHAR(300)      NULL,
        DifficultyLevel INT                NOT NULL,
        IsActive        BIT                NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT (1),
        CreatedAt       DATETIME2          NOT NULL CONSTRAINT DF_Categories_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_Categories_DifficultyLevel CHECK (DifficultyLevel BETWEEN 1 AND 5)
    );
    CREATE UNIQUE INDEX IX_Categories_DifficultyLevel ON dbo.Categories (DifficultyLevel);
END
GO

-- Preguntas: cada una pertenece a una categoría
IF OBJECT_ID('dbo.Questions') IS NULL
BEGIN
    CREATE TABLE dbo.Questions (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Questions PRIMARY KEY,
        CategoryId INT               NOT NULL,
        Text       NVARCHAR(500)     NOT NULL,
        IsActive   BIT               NOT NULL CONSTRAINT DF_Questions_IsActive DEFAULT (1),
        CreatedAt  DATETIME2         NOT NULL CONSTRAINT DF_Questions_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_Questions_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (Id)
    );
    CREATE INDEX IX_Questions_CategoryId ON dbo.Questions (CategoryId);
END
GO

-- Opciones de respuesta: 4 por pregunta, solo una correcta
IF OBJECT_ID('dbo.AnswerOptions') IS NULL
BEGIN
    CREATE TABLE dbo.AnswerOptions (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AnswerOptions PRIMARY KEY,
        QuestionId INT               NOT NULL,
        Text       NVARCHAR(300)     NOT NULL,
        IsCorrect  BIT               NOT NULL CONSTRAINT DF_AnswerOptions_IsCorrect DEFAULT (0),
        OrderIndex INT               NOT NULL,
        CONSTRAINT FK_AnswerOptions_Questions FOREIGN KEY (QuestionId) REFERENCES dbo.Questions (Id) ON DELETE CASCADE,
        CONSTRAINT CK_AnswerOptions_OrderIndex CHECK (OrderIndex BETWEEN 1 AND 4)
    );
    CREATE UNIQUE INDEX IX_AnswerOptions_QuestionId_OrderIndex ON dbo.AnswerOptions (QuestionId, OrderIndex);
END
GO

-- Configuración del juego: premios por ronda (solo una configuración activa)
IF OBJECT_ID('dbo.GameConfigurations') IS NULL
BEGIN
    CREATE TABLE dbo.GameConfigurations (
        Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GameConfigurations PRIMARY KEY,
        Name      NVARCHAR(100)     NOT NULL,
        IsActive  BIT               NOT NULL CONSTRAINT DF_GameConfigurations_IsActive DEFAULT (0),
        CreatedAt DATETIME2         NOT NULL CONSTRAINT DF_GameConfigurations_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
END
GO

IF OBJECT_ID('dbo.RoundPrizes') IS NULL
BEGIN
    CREATE TABLE dbo.RoundPrizes (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RoundPrizes PRIMARY KEY,
        GameConfigurationId INT               NOT NULL,
        RoundNumber         INT               NOT NULL,
        Prize               DECIMAL(18,2)     NOT NULL,
        CONSTRAINT FK_RoundPrizes_GameConfigurations FOREIGN KEY (GameConfigurationId)
            REFERENCES dbo.GameConfigurations (Id) ON DELETE CASCADE,
        CONSTRAINT CK_RoundPrizes_RoundNumber CHECK (RoundNumber BETWEEN 1 AND 5),
        CONSTRAINT CK_RoundPrizes_Prize CHECK (Prize > 0)
    );
    CREATE UNIQUE INDEX IX_RoundPrizes_GameConfigurationId_RoundNumber
        ON dbo.RoundPrizes (GameConfigurationId, RoundNumber);
END
GO

-- Partidas
-- Status: 1=InProgress, 2=Won, 3=Lost, 4=Retired, 5=ForcedEnd
IF OBJECT_ID('dbo.Games') IS NULL
BEGIN
    CREATE TABLE dbo.Games (
        Id                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Games PRIMARY KEY
                                             CONSTRAINT DF_Games_Id DEFAULT (NEWID()),
        PlayerName          NVARCHAR(100)    NOT NULL,
        GameConfigurationId INT              NOT NULL,
        Status              INT              NOT NULL CONSTRAINT DF_Games_Status DEFAULT (1),
        CurrentRound        INT              NOT NULL CONSTRAINT DF_Games_CurrentRound DEFAULT (1),
        AccumulatedPrize    DECIMAL(18,2)    NOT NULL CONSTRAINT DF_Games_AccumulatedPrize DEFAULT (0),
        FinalPrize          DECIMAL(18,2)    NOT NULL CONSTRAINT DF_Games_FinalPrize DEFAULT (0),
        StartedAt           DATETIME2        NOT NULL CONSTRAINT DF_Games_StartedAt DEFAULT (SYSUTCDATETIME()),
        FinishedAt          DATETIME2        NULL,
        CONSTRAINT FK_Games_GameConfigurations FOREIGN KEY (GameConfigurationId)
            REFERENCES dbo.GameConfigurations (Id),
        CONSTRAINT CK_Games_Status CHECK (Status BETWEEN 1 AND 5),
        CONSTRAINT CK_Games_CurrentRound CHECK (CurrentRound BETWEEN 1 AND 5)
    );
    CREATE INDEX IX_Games_GameConfigurationId ON dbo.Games (GameConfigurationId);
END
GO

-- Rondas jugadas dentro de cada partida
-- Status: 1=Pending, 2=AnsweredCorrect, 3=AnsweredIncorrect, 4=NotAnswered
IF OBJECT_ID('dbo.GameRounds') IS NULL
BEGIN
    CREATE TABLE dbo.GameRounds (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GameRounds PRIMARY KEY,
        GameId           UNIQUEIDENTIFIER  NOT NULL,
        RoundNumber      INT               NOT NULL,
        QuestionId       INT               NOT NULL,
        Prize            DECIMAL(18,2)     NOT NULL,
        Status           INT               NOT NULL CONSTRAINT DF_GameRounds_Status DEFAULT (1),
        SelectedOptionId INT               NULL,
        CreatedAt        DATETIME2         NOT NULL CONSTRAINT DF_GameRounds_CreatedAt DEFAULT (SYSUTCDATETIME()),
        AnsweredAt       DATETIME2         NULL,
        CONSTRAINT FK_GameRounds_Games FOREIGN KEY (GameId) REFERENCES dbo.Games (Id) ON DELETE CASCADE,
        CONSTRAINT FK_GameRounds_Questions FOREIGN KEY (QuestionId) REFERENCES dbo.Questions (Id),
        CONSTRAINT FK_GameRounds_AnswerOptions FOREIGN KEY (SelectedOptionId) REFERENCES dbo.AnswerOptions (Id),
        CONSTRAINT CK_GameRounds_RoundNumber CHECK (RoundNumber BETWEEN 1 AND 5),
        CONSTRAINT CK_GameRounds_Status CHECK (Status BETWEEN 1 AND 4)
    );
    CREATE UNIQUE INDEX IX_GameRounds_GameId_RoundNumber ON dbo.GameRounds (GameId, RoundNumber);
    CREATE INDEX IX_GameRounds_QuestionId ON dbo.GameRounds (QuestionId);
END
GO

/* =========================== 2. DATOS SEMILLA ============================= */
/* El bloque es idempotente: solo inserta si las tablas están vacías.         */

-- Configuración por defecto: premios crecientes, la ronda 5 es el premio mayor
IF NOT EXISTS (SELECT 1 FROM dbo.GameConfigurations)
BEGIN
    INSERT INTO dbo.GameConfigurations (Name, IsActive) VALUES (N'Configuración por defecto', 1);

    DECLARE @configId INT = SCOPE_IDENTITY();
    INSERT INTO dbo.RoundPrizes (GameConfigurationId, RoundNumber, Prize) VALUES
        (@configId, 1,   100000),
        (@configId, 2,   250000),
        (@configId, 3,   500000),
        (@configId, 4,  1000000),
        (@configId, 5,  5000000);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
BEGIN
    SET IDENTITY_INSERT dbo.Categories ON;
    INSERT INTO dbo.Categories (Id, Name, Description, DifficultyLevel, IsActive) VALUES
        (1, N'Conocimientos Básicos', N'Preguntas de calentamiento, nivel muy fácil.', 1, 1),
        (2, N'Geografía',             N'Países, capitales y accidentes geográficos.',  2, 1),
        (3, N'Historia',              N'Acontecimientos y personajes históricos.',     3, 1),
        (4, N'Ciencia y Tecnología',  N'Física, química, biología y computación.',     4, 1),
        (5, N'Nivel Experto',         N'Preguntas de máxima dificultad para el premio mayor.', 5, 1);
    SET IDENTITY_INSERT dbo.Categories OFF;

    SET IDENTITY_INSERT dbo.Questions ON;
    INSERT INTO dbo.Questions (Id, CategoryId, Text, IsActive) VALUES
        -- Nivel 1: Conocimientos Básicos
        ( 1, 1, N'¿Cuántos días tiene una semana?', 1),
        ( 2, 1, N'¿De qué color es el cielo en un día despejado?', 1),
        ( 3, 1, N'¿Cuántas patas tiene un perro?', 1),
        ( 4, 1, N'¿Cuál es el primer mes del año?', 1),
        ( 5, 1, N'¿Cuánto es 2 + 2?', 1),
        ( 6, 1, N'¿Qué animal dice "miau"?', 1),
        -- Nivel 2: Geografía
        ( 7, 2, N'¿Cuál es la capital de Colombia?', 1),
        ( 8, 2, N'¿Cuál es el río más caudaloso del mundo?', 1),
        ( 9, 2, N'¿En qué continente está Egipto?', 1),
        (10, 2, N'¿Cuál es el océano más grande del planeta?', 1),
        (11, 2, N'¿Cuál es la capital de Francia?', 1),
        (12, 2, N'¿Qué país europeo tiene forma de bota?', 1),
        -- Nivel 3: Historia
        (13, 3, N'¿En qué año llegó Cristóbal Colón a América?', 1),
        (14, 3, N'¿Quién es conocido como el Libertador de Colombia?', 1),
        (15, 3, N'¿En qué año terminó la Segunda Guerra Mundial?', 1),
        (16, 3, N'¿Qué civilización construyó Machu Picchu?', 1),
        (17, 3, N'¿Quién pintó la Mona Lisa?', 1),
        (18, 3, N'¿En qué año cayó el Muro de Berlín?', 1),
        -- Nivel 4: Ciencia y Tecnología
        (19, 4, N'¿Cuál es el elemento químico con símbolo "Au"?', 1),
        (20, 4, N'¿Cuál es la unidad de medida de la resistencia eléctrica?', 1),
        (21, 4, N'¿Quién propuso la teoría de la relatividad?', 1),
        (22, 4, N'¿Qué molécula transporta la información genética?', 1),
        (23, 4, N'¿Qué lenguaje de programación es el principal de la plataforma .NET?', 1),
        (24, 4, N'¿Cuál es la velocidad aproximada de la luz en el vacío?', 1),
        -- Nivel 5: Nivel Experto
        (25, 5, N'¿Cuál es el hueso más pequeño del cuerpo humano?', 1),
        (26, 5, N'¿Quién es considerado el padre de la computación moderna?', 1),
        (27, 5, N'¿Cuál es el número primo más pequeño mayor que 100?', 1),
        (28, 5, N'¿En qué categoría ganó Gabriel García Márquez el Premio Nobel en 1982?', 1),
        (29, 5, N'¿Cuál es la capital de Kazajistán?', 1),
        (30, 5, N'En estructuras de datos, ¿cuál funciona bajo el principio LIFO?', 1);
    SET IDENTITY_INSERT dbo.Questions OFF;

    INSERT INTO dbo.AnswerOptions (QuestionId, Text, IsCorrect, OrderIndex) VALUES
        ( 1, N'Cinco', 0, 1), ( 1, N'Seis', 0, 2), ( 1, N'Siete', 1, 3), ( 1, N'Ocho', 0, 4),
        ( 2, N'Verde', 0, 1), ( 2, N'Azul', 1, 2), ( 2, N'Rojo', 0, 3), ( 2, N'Amarillo', 0, 4),
        ( 3, N'Dos', 0, 1), ( 3, N'Tres', 0, 2), ( 3, N'Cuatro', 1, 3), ( 3, N'Seis', 0, 4),
        ( 4, N'Diciembre', 0, 1), ( 4, N'Enero', 1, 2), ( 4, N'Febrero', 0, 3), ( 4, N'Marzo', 0, 4),
        ( 5, N'Tres', 0, 1), ( 5, N'Cuatro', 1, 2), ( 5, N'Cinco', 0, 3), ( 5, N'Seis', 0, 4),
        ( 6, N'El perro', 0, 1), ( 6, N'La vaca', 0, 2), ( 6, N'El gato', 1, 3), ( 6, N'El pato', 0, 4),

        ( 7, N'Medellín', 0, 1), ( 7, N'Cali', 0, 2), ( 7, N'Bogotá', 1, 3), ( 7, N'Barranquilla', 0, 4),
        ( 8, N'Nilo', 0, 1), ( 8, N'Amazonas', 1, 2), ( 8, N'Misisipi', 0, 3), ( 8, N'Yangtsé', 0, 4),
        ( 9, N'Asia', 0, 1), ( 9, N'Europa', 0, 2), ( 9, N'África', 1, 3), ( 9, N'Oceanía', 0, 4),
        (10, N'Atlántico', 0, 1), (10, N'Índico', 0, 2), (10, N'Ártico', 0, 3), (10, N'Pacífico', 1, 4),
        (11, N'Lyon', 0, 1), (11, N'Marsella', 0, 2), (11, N'París', 1, 3), (11, N'Niza', 0, 4),
        (12, N'España', 0, 1), (12, N'Italia', 1, 2), (12, N'Portugal', 0, 3), (12, N'Grecia', 0, 4),

        (13, N'1492', 1, 1), (13, N'1500', 0, 2), (13, N'1485', 0, 3), (13, N'1510', 0, 4),
        (14, N'Francisco de Paula Santander', 0, 1), (14, N'Simón Bolívar', 1, 2), (14, N'Antonio Nariño', 0, 3), (14, N'José María Córdova', 0, 4),
        (15, N'1943', 0, 1), (15, N'1944', 0, 2), (15, N'1945', 1, 3), (15, N'1946', 0, 4),
        (16, N'Los aztecas', 0, 1), (16, N'Los mayas', 0, 2), (16, N'Los incas', 1, 3), (16, N'Los olmecas', 0, 4),
        (17, N'Miguel Ángel', 0, 1), (17, N'Rafael', 0, 2), (17, N'Donatello', 0, 3), (17, N'Leonardo da Vinci', 1, 4),
        (18, N'1987', 0, 1), (18, N'1989', 1, 2), (18, N'1991', 0, 3), (18, N'1993', 0, 4),

        (19, N'Plata', 0, 1), (19, N'Aluminio', 0, 2), (19, N'Oro', 1, 3), (19, N'Argón', 0, 4),
        (20, N'Voltio', 0, 1), (20, N'Amperio', 0, 2), (20, N'Vatio', 0, 3), (20, N'Ohmio', 1, 4),
        (21, N'Isaac Newton', 0, 1), (21, N'Albert Einstein', 1, 2), (21, N'Niels Bohr', 0, 3), (21, N'Max Planck', 0, 4),
        (22, N'ARN mensajero', 0, 1), (22, N'ADN', 1, 2), (22, N'Proteína', 0, 3), (22, N'Glucosa', 0, 4),
        (23, N'Java', 0, 1), (23, N'Python', 0, 2), (23, N'C#', 1, 3), (23, N'Ruby', 0, 4),
        (24, N'150.000 km/s', 0, 1), (24, N'300.000 km/s', 1, 2), (24, N'450.000 km/s', 0, 3), (24, N'600.000 km/s', 0, 4),

        (25, N'El estribo', 1, 1), (25, N'El martillo', 0, 2), (25, N'El yunque', 0, 3), (25, N'La falange distal', 0, 4),
        (26, N'Charles Babbage', 0, 1), (26, N'Alan Turing', 1, 2), (26, N'John von Neumann', 0, 3), (26, N'Ada Lovelace', 0, 4),
        (27, N'101', 1, 1), (27, N'103', 0, 2), (27, N'107', 0, 3), (27, N'109', 0, 4),
        (28, N'Paz', 0, 1), (28, N'Economía', 0, 2), (28, N'Literatura', 1, 3), (28, N'Medicina', 0, 4),
        (29, N'Almaty', 0, 1), (29, N'Astaná', 1, 2), (29, N'Taskent', 0, 3), (29, N'Biskek', 0, 4),
        (30, N'Cola (Queue)', 0, 1), (30, N'Lista enlazada', 0, 2), (30, N'Pila (Stack)', 1, 3), (30, N'Árbol binario', 0, 4);
END
GO

/* ========================== 3. VERIFICACIÓN =============================== */

SELECT 'Categorias'     AS Tabla, COUNT(*) AS Registros FROM dbo.Categories
UNION ALL SELECT 'Preguntas',      COUNT(*) FROM dbo.Questions
UNION ALL SELECT 'Opciones',       COUNT(*) FROM dbo.AnswerOptions
UNION ALL SELECT 'Configuraciones',COUNT(*) FROM dbo.GameConfigurations
UNION ALL SELECT 'PremiosRonda',   COUNT(*) FROM dbo.RoundPrizes;
GO
