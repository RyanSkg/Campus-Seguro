IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE TABLE [PontosDeApoio] (
        [Id] int NOT NULL IDENTITY,
        [Codigo] nvarchar(20) NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [Localizacao] nvarchar(150) NOT NULL,
        [CategoriaPadrao] nvarchar(20) NOT NULL,
        [Ativo] bit NOT NULL,
        [ChaveDoDispositivo] nvarchar(64) NOT NULL,
        [UltimoSinal] datetime2 NULL,
        [DataDeCadastro] datetime2 NOT NULL,
        CONSTRAINT [PK_PontosDeApoio] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Usuarios] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [SenhaHash] nvarchar(max) NOT NULL,
        [Perfil] nvarchar(20) NOT NULL,
        [DataDeCadastro] datetime2 NOT NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE TABLE [Ocorrencias] (
        [Id] int NOT NULL IDENTITY,
        [PontoDeApoioId] int NOT NULL,
        [Tipo] nvarchar(30) NOT NULL,
        [Categoria] nvarchar(20) NULL,
        [Status] nvarchar(20) NOT NULL,
        [Origem] nvarchar(20) NOT NULL,
        [Observacao] nvarchar(500) NULL,
        [DataDeAbertura] datetime2 NOT NULL,
        [DataDeConclusao] datetime2 NULL,
        [ResponsavelId] int NULL,
        CONSTRAINT [PK_Ocorrencias] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Ocorrencias_PontosDeApoio_PontoDeApoioId] FOREIGN KEY ([PontoDeApoioId]) REFERENCES [PontosDeApoio] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Ocorrencias_Usuarios_ResponsavelId] FOREIGN KEY ([ResponsavelId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Ocorrencias_PontoDeApoioId] ON [Ocorrencias] ([PontoDeApoioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Ocorrencias_ResponsavelId] ON [Ocorrencias] ([ResponsavelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE INDEX [IX_Ocorrencias_Status] ON [Ocorrencias] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PontosDeApoio_ChaveDoDispositivo] ON [PontosDeApoio] ([ChaveDoDispositivo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PontosDeApoio_Codigo] ON [PontosDeApoio] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Usuarios_Email] ON [Usuarios] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211141358_CriacaoInicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211141358_CriacaoInicial', N'10.0.0');
END;

COMMIT;
GO

