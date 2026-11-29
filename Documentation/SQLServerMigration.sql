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
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [BenefitCategories] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_BenefitCategories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [Departments] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ShortName] nvarchar(20) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [Orders] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(50) NOT NULL,
        [Date] datetime2 NOT NULL,
        [OrderType] nvarchar(max) NOT NULL,
        [SignedBy] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [StudyPrograms] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(10) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Profile] nvarchar(max) NOT NULL,
        [Level] nvarchar(50) NOT NULL,
        [StudyForm] nvarchar(50) NOT NULL,
        [DurationYears] float NOT NULL,
        [DepartmentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_StudyPrograms] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudyPrograms_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [StudyGroups] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [Course] int NOT NULL,
        [EnrollmentYear] int NOT NULL,
        [StudyProgramId] uniqueidentifier NOT NULL,
        [CuratorUserId] uniqueidentifier NULL,
        CONSTRAINT [PK_StudyGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudyGroups_StudyPrograms_StudyProgramId] FOREIGN KEY ([StudyProgramId]) REFERENCES [StudyPrograms] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [Students] (
        [Id] uniqueidentifier NOT NULL,
        [LastName] nvarchar(100) NOT NULL,
        [FirstName] nvarchar(100) NOT NULL,
        [MiddleName] nvarchar(100) NOT NULL,
        [BirthDate] datetime2 NOT NULL,
        [Gender] nvarchar(max) NOT NULL,
        [Citizenship] nvarchar(max) NOT NULL,
        [RecordBookNumber] nvarchar(20) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [FundingBasis] nvarchar(20) NOT NULL,
        [StudyGroupId] uniqueidentifier NULL,
        CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Students_StudyGroups_StudyGroupId] FOREIGN KEY ([StudyGroupId]) REFERENCES [StudyGroups] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [BenefitCategoryStudent] (
        [BenefitsId] uniqueidentifier NOT NULL,
        [StudentsId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_BenefitCategoryStudent] PRIMARY KEY ([BenefitsId], [StudentsId]),
        CONSTRAINT [FK_BenefitCategoryStudent_BenefitCategories_BenefitsId] FOREIGN KEY ([BenefitsId]) REFERENCES [BenefitCategories] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_BenefitCategoryStudent_Students_StudentsId] FOREIGN KEY ([StudentsId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [Contacts] (
        [Id] uniqueidentifier NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [IsPrimary] bit NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Contacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contacts_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [IdentityDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [DocumentType] nvarchar(max) NOT NULL,
        [Series] nvarchar(max) NOT NULL,
        [Number] nvarchar(max) NOT NULL,
        [IssueDate] datetime2 NOT NULL,
        [IssuedBy] nvarchar(max) NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_IdentityDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IdentityDocuments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [MovementEvents] (
        [Id] uniqueidentifier NOT NULL,
        [EventType] nvarchar(30) NOT NULL,
        [EffectiveDate] datetime2 NOT NULL,
        [PreviousStatus] nvarchar(20) NOT NULL,
        [NewStatus] nvarchar(20) NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [FromGroupId] uniqueidentifier NULL,
        [ToGroupId] uniqueidentifier NULL,
        CONSTRAINT [PK_MovementEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MovementEvents_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovementEvents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_MovementEvents_StudyGroups_FromGroupId] FOREIGN KEY ([FromGroupId]) REFERENCES [StudyGroups] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovementEvents_StudyGroups_ToGroupId] FOREIGN KEY ([ToGroupId]) REFERENCES [StudyGroups] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [PreviousEducations] (
        [Id] uniqueidentifier NOT NULL,
        [Level] nvarchar(max) NOT NULL,
        [Institution] nvarchar(max) NOT NULL,
        [GraduationYear] int NOT NULL,
        [DocumentType] nvarchar(max) NOT NULL,
        [DocumentNumber] nvarchar(max) NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PreviousEducations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PreviousEducations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE TABLE [Representatives] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Relationship] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Representatives] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Representatives_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BenefitCategoryStudent_StudentsId] ON [BenefitCategoryStudent] ([StudentsId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Contacts_StudentId] ON [Contacts] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IdentityDocuments_StudentId] ON [IdentityDocuments] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovementEvents_FromGroupId] ON [MovementEvents] ([FromGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovementEvents_OrderId] ON [MovementEvents] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovementEvents_StudentId] ON [MovementEvents] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovementEvents_ToGroupId] ON [MovementEvents] ([ToGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PreviousEducations_StudentId] ON [PreviousEducations] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Representatives_StudentId] ON [Representatives] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Students_RecordBookNumber] ON [Students] ([RecordBookNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Students_StudyGroupId] ON [Students] ([StudyGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudyGroups_StudyProgramId] ON [StudyGroups] ([StudyProgramId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudyPrograms_DepartmentId] ON [StudyPrograms] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026161440_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261026161440_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    IF EXISTS (SELECT 1 FROM [Students] WHERE [FundingBasis] = N'Targeted')
                    THROW 51000, N'Есть записи Targeted. Для них требуется явное сопоставление финансирования; см. README.md, раздел переноса старой базы.', 1;
                    IF EXISTS (SELECT 1 FROM [Orders] GROUP BY [Number], DATEPART(year,[Date]) HAVING COUNT(*) > 1)
                    THROW 51001, N'Устраните повторяющиеся номера приказов в пределах года перед обновлением.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] DROP CONSTRAINT [FK_MovementEvents_Students_StudentId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    DROP INDEX [IX_MovementEvents_StudentId] ON [MovementEvents];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [Students] ADD [IsTargeted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [Students] ADD [LastMovementDate] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [Students] ADD [MovementSequence] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD [NewFundingBasis] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD [NewIsTargeted] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD [PreviousFundingBasis] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD [PreviousIsTargeted] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD [SequenceNumber] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    EXEC(N'ALTER TABLE [Orders] ADD [Year] AS DATEPART(year, [Date]) PERSISTED');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ;WITH numbered AS (
                    SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [StudentId] ORDER BY [EffectiveDate], [Id]) AS n
                    FROM [MovementEvents])
                    UPDATE m SET [SequenceNumber] = n.n FROM [MovementEvents] m JOIN numbered n ON n.[Id] = m.[Id];
                    UPDATE s SET [LastMovementDate] = h.lastDate, [MovementSequence] = h.lastNumber
                    FROM [Students] s JOIN (
                        SELECT [StudentId], MAX([EffectiveDate]) AS lastDate, MAX([SequenceNumber]) AS lastNumber
                        FROM [MovementEvents] GROUP BY [StudentId]) h ON h.[StudentId] = s.[Id];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Number_Year] ON [Orders] ([Number], [Year]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MovementEvents_StudentId_SequenceNumber] ON [MovementEvents] ([StudentId], [SequenceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    ALTER TABLE [MovementEvents] ADD CONSTRAINT [FK_MovementEvents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115165931_PreserveHistoryAndFunding'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115165931_PreserveHistoryAndFunding', N'10.0.15');
END;

COMMIT;
GO

