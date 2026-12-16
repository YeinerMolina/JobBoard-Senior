/* =========================================================
   JobBoard - Script de base de datos
   Crea la base "elempleo", la tabla dbo.JobOffers y datos de ejemplo.
   Se puede ejecutar varias veces sin errores ni duplicados.
   ========================================================= */

USE [master];
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'elempleo')
BEGIN
    CREATE DATABASE [elempleo];
    PRINT 'Base de datos "elempleo" creada correctamente.';
END
ELSE
BEGIN
    PRINT 'La base de datos "elempleo" ya existe.';
END
GO

USE [elempleo];
GO

--*********************************************************
-- Tabla
--*********************************************************

IF OBJECT_ID(N'dbo.JobOffers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.JobOffers
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_JobOffers PRIMARY KEY,
        Title         NVARCHAR(120)     NOT NULL,
        [Description] NVARCHAR(4000)    NOT NULL,
        [Location]    NVARCHAR(120)     NOT NULL,
        Salary        DECIMAL(18,2)     NOT NULL CONSTRAINT DF_JobOffers_Salary DEFAULT (0),
        ContractType  INT               NOT NULL CONSTRAINT DF_JobOffers_ContractType DEFAULT (0),
        PublishedAt   DATETIME2(0)      NOT NULL CONSTRAINT DF_JobOffers_PublishedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     DATETIME2(0)      NULL,
        IsActive      BIT               NOT NULL CONSTRAINT DF_JobOffers_IsActive DEFAULT (1)
    );

    ALTER TABLE dbo.JobOffers
    ADD CONSTRAINT CK_JobOffers_ContractType CHECK (ContractType BETWEEN 0 AND 5);

    CREATE NONCLUSTERED INDEX IX_JobOffers_IsActive_PublishedAt
        ON dbo.JobOffers (IsActive, PublishedAt);

    CREATE NONCLUSTERED INDEX IX_JobOffers_Location
        ON dbo.JobOffers ([Location]);

    PRINT 'Tabla dbo.JobOffers creada.';
END
GO

--*********************************************************
-- Datos de ejemplo (solo si la tabla está vacía)
-- Fechas relativas a la ejecución (UTC) y algunas ofertas inactivas.
--*********************************************************

IF NOT EXISTS (SELECT 1 FROM dbo.JobOffers)
BEGIN
    DECLARE @now DATETIME2(0) = SYSUTCDATETIME();

    INSERT INTO dbo.JobOffers (Title, [Description], [Location], Salary, ContractType, PublishedAt, IsActive)
    VALUES
    (N'Desarrollador .NET Senior',   N'Construcción de APIs en ASP.NET y EF6. 5+ años, patrones SOLID.',            N'Bogotá',             12000000, 1, DATEADD(HOUR,  -2, @now), 1),
    (N'Analista QA',                 N'Pruebas manuales/automatizadas, diseño de planes de prueba, Jira.',          N'Medellín',            6000000, 1, DATEADD(HOUR, -20, @now), 1),
    (N'Diseñador UX/UI',             N'Wireframes, prototipos y diseño responsivo. Figma, Design Systems.',          N'Bogotá',              7500000, 5, DATEADD(DAY,   -1, @now), 1),
    (N'Data Engineer',               N'Pipelines con SQL Server, SSIS/ADF, orquestación y data quality.',            N'Remoto - Colombia',  14000000, 1, DATEADD(DAY,   -3, @now), 1),
    (N'DevOps Engineer',             N'CI/CD, Azure DevOps, IaC, observabilidad y seguridad.',                       N'Cali',               13000000, 1, DATEADD(DAY,   -5, @now), 0),
    (N'Product Owner',               N'Gestión de backlog, historias de usuario, métricas de producto.',             N'Bogotá',             11000000, 1, DATEADD(DAY,   -8, @now), 1),
    (N'Soporte Técnico N2',          N'Atención a incidentes, documentación, escalamiento y SLAs.',                  N'Barranquilla',        3500000, 2, DATEADD(DAY,  -12, @now), 1),
    (N'Practicante de Desarrollo',   N'Apoyo en mantenimiento y pruebas. Convenio universitario.',                   N'Bogotá',              1500000, 4, DATEADD(DAY,  -15, @now), 1),
    (N'Scrum Master',                N'Facilitación de ceremonias, remoción de impedimentos, métricas ágiles.',      N'Medellín',           10000000, 3, DATEADD(DAY,  -30, @now), 0),
    (N'Backend Node.js Semi Senior', N'APIs REST, autenticación, SQL/NoSQL, buenas prácticas.',                      N'Bucaramanga',         8500000, 1, DATEADD(DAY,  -45, @now), 1),
    (N'Analista de Datos Junior',    N'Reportes en Power BI, SQL básico y limpieza de datos.',                       N'Remoto - Colombia',         0, 2, DATEADD(DAY,   -2, @now), 1),
    (N'Arquitecto de Soluciones',    N'Diseño de arquitectura en Azure, integración de sistemas y gobierno técnico.', N'Bogotá',             18000000, 5, DATEADD(DAY,  -60, @now), 0);

    PRINT 'Datos de ejemplo insertados.';
END
ELSE
BEGIN
    PRINT 'La tabla dbo.JobOffers ya tiene datos; no se insertan datos de ejemplo.';
END
GO

--*********************************************************
-- Versión de fila para detectar ediciones al mismo tiempo.
-- Va aparte del CREATE TABLE para que también llegue a las bases ya creadas.
--*********************************************************

IF COL_LENGTH(N'dbo.JobOffers', N'RowVersion') IS NULL
BEGIN
    ALTER TABLE dbo.JobOffers ADD [RowVersion] ROWVERSION NOT NULL;

    PRINT 'Columna RowVersion agregada a dbo.JobOffers.';
END
GO

--*********************************************************
-- Postulaciones
--*********************************************************

IF OBJECT_ID(N'dbo.JobApplications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.JobApplications
    (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_JobApplications PRIMARY KEY CLUSTERED,
        JobOfferId INT               NOT NULL,
        Name       NVARCHAR(120)     NOT NULL,
        Email      NVARCHAR(254)     NOT NULL,
        AppliedAt  DATETIME2(0)      NOT NULL CONSTRAINT DF_JobApplications_AppliedAt DEFAULT (SYSUTCDATETIME())
    );

    PRINT 'Tabla dbo.JobApplications creada.';
END
GO

IF OBJECT_ID(N'dbo.FK_JobApplications_JobOffers', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.JobApplications
    ADD CONSTRAINT FK_JobApplications_JobOffers FOREIGN KEY (JobOfferId) REFERENCES dbo.JobOffers(Id);

    PRINT 'Llave foránea FK_JobApplications_JobOffers creada.';
END
GO

-- Este índice impide postular dos veces con el mismo correo aunque las solicitudes lleguen a la vez.
-- JobOfferId va primero porque también lo usa el conteo de postulaciones del listado del reclutador.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_JobApplications_JobOfferId_Email' AND object_id = OBJECT_ID(N'dbo.JobApplications'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_JobApplications_JobOfferId_Email ON dbo.JobApplications (JobOfferId, Email);

    PRINT 'Índice UX_JobApplications_JobOfferId_Email creado.';
END
GO
