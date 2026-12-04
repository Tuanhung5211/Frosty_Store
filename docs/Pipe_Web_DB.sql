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
CREATE TABLE [Games] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [CoverImagePath] nvarchar(500) NULL,
    [Price] decimal(18,2) NOT NULL,
    [SalePrice] decimal(18,2) NULL,
    [Status] nvarchar(20) NOT NULL,
    [IsDeleted] bit NOT NULL,
    [PublisherId] int NOT NULL,
    CONSTRAINT [PK_Games] PRIMARY KEY ([Id])
);

CREATE TABLE [Genres] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    CONSTRAINT [PK_Genres] PRIMARY KEY ([Id])
);

CREATE TABLE [Roles] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [Description] nvarchar(500) NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
);

CREATE TABLE [GameGenres] (
    [GamesId] int NOT NULL,
    [GenresId] int NOT NULL,
    CONSTRAINT [PK_GameGenres] PRIMARY KEY ([GamesId], [GenresId]),
    CONSTRAINT [FK_GameGenres_Games_GamesId] FOREIGN KEY ([GamesId]) REFERENCES [Games] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_GameGenres_Genres_GenresId] FOREIGN KEY ([GenresId]) REFERENCES [Genres] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(50) NOT NULL,
    [PasswordHash] nvarchar(500) NOT NULL,
    [Email] nvarchar(100) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [OrderCode] nvarchar(30) NOT NULL,
    [UserId] int NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Note] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Orders_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Wallets] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Balance] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_Wallets] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Wallets_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [GameKeys] (
    [Id] int NOT NULL IDENTITY,
    [Key] nvarchar(100) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [GameId] int NOT NULL,
    [OrderId] int NULL,
    CONSTRAINT [PK_GameKeys] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_GameKeys_Games_GameId] FOREIGN KEY ([GameId]) REFERENCES [Games] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GameKeys_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE SET NULL
);

CREATE TABLE [OrderItems] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [GameId] int NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrderItems_Games_GameId] FOREIGN KEY ([GameId]) REFERENCES [Games] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_GameGenres_GenresId] ON [GameGenres] ([GenresId]);

CREATE INDEX [IX_GameKeys_GameId] ON [GameKeys] ([GameId]);

CREATE UNIQUE INDEX [IX_GameKeys_Key] ON [GameKeys] ([Key]);

CREATE INDEX [IX_GameKeys_OrderId] ON [GameKeys] ([OrderId]);

CREATE INDEX [IX_Games_Title] ON [Games] ([Title]);

CREATE UNIQUE INDEX [IX_Genres_Name] ON [Genres] ([Name]);

CREATE INDEX [IX_OrderItems_GameId] ON [OrderItems] ([GameId]);

CREATE INDEX [IX_OrderItems_OrderId] ON [OrderItems] ([OrderId]);

CREATE UNIQUE INDEX [IX_Orders_OrderCode] ON [Orders] ([OrderCode]);

CREATE INDEX [IX_Orders_UserId] ON [Orders] ([UserId]);

CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]);

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);

CREATE INDEX [IX_Users_RoleId] ON [Users] ([RoleId]);

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);

CREATE UNIQUE INDEX [IX_Wallets_UserId] ON [Wallets] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261116152615_InitialCreate', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [TopUpRequests] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Description] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CompletedAt] datetime2 NULL,
    CONSTRAINT [PK_TopUpRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TopUpRequests_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_TopUpRequests_UserId] ON [TopUpRequests] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261116155509_AddTopUpRequest', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Users] ADD [Country] nvarchar(100) NULL;

ALTER TABLE [Users] ADD [JoinedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME());

ALTER TABLE [Users] ADD [UpdatedAt] datetime2 NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261116165010_AddUserProfileFields', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [Reviews] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [GameId] int NOT NULL,
    [Rating] int NOT NULL,
    [Content] nvarchar(1000) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Reviews_Rating] CHECK (Rating >= 1 AND Rating <= 5),
    CONSTRAINT [FK_Reviews_Games_GameId] FOREIGN KEY ([GameId]) REFERENCES [Games] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Reviews_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Reviews_GameId] ON [Reviews] ([GameId]);

CREATE UNIQUE INDEX [IX_Reviews_UserId_GameId] ON [Reviews] ([UserId], [GameId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261116165927_AddReview', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [Wishlists] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [GameId] int NOT NULL,
    [AddedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Wishlists] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Wishlists_Games_GameId] FOREIGN KEY ([GameId]) REFERENCES [Games] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Wishlists_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Wishlists_GameId] ON [Wishlists] ([GameId]);

CREATE UNIQUE INDEX [IX_Wishlists_UserId_GameId] ON [Wishlists] ([UserId], [GameId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117085312_AddWishlist', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [Notifications] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Content] nvarchar(500) NOT NULL,
    [Type] nvarchar(50) NOT NULL,
    [Link] nvarchar(500) NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Notifications_UserId] ON [Notifications] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117090233_AddNotification', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [SupportTickets] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NULL,
    [Email] nvarchar(100) NOT NULL,
    [Subject] nvarchar(200) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [Category] nvarchar(50) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [AdminNote] nvarchar(1000) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ResolvedAt] datetime2 NULL,
    CONSTRAINT [PK_SupportTickets] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SupportTickets_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE SET NULL
);

CREATE INDEX [IX_SupportTickets_UserId] ON [SupportTickets] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117092229_AddSupportTicket', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Users] ADD [SecurityStamp] nvarchar(64) NULL DEFAULT (NEWID());

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117095901_AddUserSecurityStamp', N'10.0.12');

COMMIT;
GO

