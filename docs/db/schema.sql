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
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [ApplicationStatus] (
        [StatusId] tinyint NOT NULL,
        [StatusName] nvarchar(30) NOT NULL,
        [IsFinal] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_ApplicationStatus] PRIMARY KEY ([StatusId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Department] (
        [DepartmentId] smallint NOT NULL IDENTITY,
        [DepartmentName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Department] PRIMARY KEY ([DepartmentId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [DocumentType] (
        [DocumentTypeId] smallint NOT NULL IDENTITY,
        [DocumentName] nvarchar(80) NOT NULL,
        CONSTRAINT [PK_DocumentType] PRIMARY KEY ([DocumentTypeId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Region] (
        [RegionId] tinyint NOT NULL,
        [RegionName] nvarchar(60) NOT NULL,
        CONSTRAINT [PK_Region] PRIMARY KEY ([RegionId])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Role] (
        [RoleId] tinyint NOT NULL,
        [RoleName] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Role] PRIMARY KEY ([RoleId]),
        CONSTRAINT [CK_Role_RoleName] CHECK ([RoleName] IN (N'Applicant', N'Registrar Officer', N'Administrator'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [StatusTransition] (
        [FromStatusId] tinyint NOT NULL,
        [ToStatusId] tinyint NOT NULL,
        CONSTRAINT [PK_StatusTransition] PRIMARY KEY ([FromStatusId], [ToStatusId]),
        CONSTRAINT [CK_StatusTransition_Different] CHECK ([FromStatusId] <> [ToStatusId]),
        CONSTRAINT [FK_StatusTransition_ApplicationStatus_FromStatusId] FOREIGN KEY ([FromStatusId]) REFERENCES [ApplicationStatus] ([StatusId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StatusTransition_ApplicationStatus_ToStatusId] FOREIGN KEY ([ToStatusId]) REFERENCES [ApplicationStatus] ([StatusId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Program] (
        [ProgramId] int NOT NULL IDENTITY,
        [DepartmentId] smallint NOT NULL,
        [ProgramName] nvarchar(120) NOT NULL,
        [DurationYears] tinyint NOT NULL,
        [MinGrade12Result] decimal(5,2) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_Program] PRIMARY KEY ([ProgramId]),
        CONSTRAINT [CK_Program_DurationYears] CHECK ([DurationYears] BETWEEN 1 AND 8),
        CONSTRAINT [CK_Program_MinGrade12Result] CHECK ([MinGrade12Result] BETWEEN 0 AND 700),
        CONSTRAINT [FK_Program_Department_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Department] ([DepartmentId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Zone] (
        [ZoneId] smallint NOT NULL IDENTITY,
        [RegionId] tinyint NOT NULL,
        [ZoneName] nvarchar(80) NOT NULL,
        CONSTRAINT [PK_Zone] PRIMARY KEY ([ZoneId]),
        CONSTRAINT [FK_Zone_Region_RegionId] FOREIGN KEY ([RegionId]) REFERENCES [Region] ([RegionId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [UserAccount] (
        [UserId] int NOT NULL IDENTITY,
        [RoleId] tinyint NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [NationalId] nvarchar(30) NULL,
        [PasswordHash] nvarchar(255) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserAccount] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_UserAccount_Role_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Role] ([RoleId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Intake] (
        [IntakeId] int NOT NULL IDENTITY,
        [ProgramId] int NOT NULL,
        [AcademicYear] nvarchar(9) NOT NULL,
        [StartDate] date NOT NULL,
        [ApplicationDeadline] date NOT NULL,
        [Capacity] smallint NOT NULL,
        CONSTRAINT [PK_Intake] PRIMARY KEY ([IntakeId]),
        CONSTRAINT [CK_Intake_AcademicYear] CHECK ([AcademicYear] LIKE '[0-9][0-9][0-9][0-9]/[0-9][0-9][0-9][0-9]'),
        CONSTRAINT [CK_Intake_Capacity] CHECK ([Capacity] > 0),
        CONSTRAINT [CK_Intake_Deadline] CHECK ([ApplicationDeadline] < [StartDate]),
        CONSTRAINT [FK_Intake_Program_ProgramId] FOREIGN KEY ([ProgramId]) REFERENCES [Program] ([ProgramId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [ProgramRequirement] (
        [ProgramId] int NOT NULL,
        [DocumentTypeId] smallint NOT NULL,
        CONSTRAINT [PK_ProgramRequirement] PRIMARY KEY ([ProgramId], [DocumentTypeId]),
        CONSTRAINT [FK_ProgramRequirement_DocumentType_DocumentTypeId] FOREIGN KEY ([DocumentTypeId]) REFERENCES [DocumentType] ([DocumentTypeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProgramRequirement_Program_ProgramId] FOREIGN KEY ([ProgramId]) REFERENCES [Program] ([ProgramId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [ApplicantProfile] (
        [UserId] int NOT NULL,
        [DateOfBirth] date NOT NULL,
        [Gender] nvarchar(10) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [ZoneId] smallint NOT NULL,
        [PreviousSchool] nvarchar(150) NOT NULL,
        [GraduationYear] smallint NOT NULL,
        [Grade12Result] decimal(5,2) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ApplicantProfile] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_ApplicantProfile_DateOfBirth] CHECK ([DateOfBirth] <= CAST(SYSUTCDATETIME() AS date)),
        CONSTRAINT [CK_ApplicantProfile_Gender] CHECK ([Gender] IN (N'Male', N'Female')),
        CONSTRAINT [CK_ApplicantProfile_Grade12Result] CHECK ([Grade12Result] BETWEEN 0 AND 700),
        CONSTRAINT [CK_ApplicantProfile_GraduationYear] CHECK ([GraduationYear] BETWEEN 2000 AND 2100),
        CONSTRAINT [FK_ApplicantProfile_UserAccount_UserId] FOREIGN KEY ([UserId]) REFERENCES [UserAccount] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicantProfile_Zone_ZoneId] FOREIGN KEY ([ZoneId]) REFERENCES [Zone] ([ZoneId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Application] (
        [ApplicationId] int NOT NULL IDENTITY,
        [TrackingNumber] nvarchar(20) NOT NULL,
        [ApplicantId] int NOT NULL,
        [IntakeId] int NOT NULL,
        [StatusId] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [SubmittedAt] datetime2 NULL,
        [WaitlistedAt] datetime2 NULL,
        CONSTRAINT [PK_Application] PRIMARY KEY ([ApplicationId]),
        CONSTRAINT [CK_Application_TrackingNumber] CHECK ([TrackingNumber] LIKE 'APP-%'),
        CONSTRAINT [FK_Application_ApplicationStatus_StatusId] FOREIGN KEY ([StatusId]) REFERENCES [ApplicationStatus] ([StatusId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Application_Intake_IntakeId] FOREIGN KEY ([IntakeId]) REFERENCES [Intake] ([IntakeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Application_UserAccount_ApplicantId] FOREIGN KEY ([ApplicantId]) REFERENCES [UserAccount] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [ApplicationDocument] (
        [DocumentId] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [DocumentTypeId] smallint NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [StoredFilePath] nvarchar(400) NOT NULL,
        [FileExtension] nvarchar(4) NOT NULL,
        [FileSizeKb] int NOT NULL,
        [UploadedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [VerificationStatus] nvarchar(15) NOT NULL DEFAULT N'Pending',
        [ReviewNote] nvarchar(300) NULL,
        [VerifiedBy] int NULL,
        [VerifiedAt] datetime2 NULL,
        CONSTRAINT [PK_ApplicationDocument] PRIMARY KEY ([DocumentId]),
        CONSTRAINT [CK_ApplicationDocument_FileExtension] CHECK ([FileExtension] IN (N'pdf', N'jpg', N'png')),
        CONSTRAINT [CK_ApplicationDocument_FileSizeKb] CHECK ([FileSizeKb] BETWEEN 1 AND 5120),
        CONSTRAINT [CK_ApplicationDocument_VerificationStatus] CHECK ([VerificationStatus] IN (N'Pending', N'Verified', N'Not Valid')),
        CONSTRAINT [FK_ApplicationDocument_Application_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [Application] ([ApplicationId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicationDocument_DocumentType_DocumentTypeId] FOREIGN KEY ([DocumentTypeId]) REFERENCES [DocumentType] ([DocumentTypeId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicationDocument_UserAccount_VerifiedBy] FOREIGN KEY ([VerifiedBy]) REFERENCES [UserAccount] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [ApplicationStatusHistory] (
        [HistoryId] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [FromStatusId] tinyint NULL,
        [ToStatusId] tinyint NOT NULL,
        [ChangedBy] int NULL,
        [ChangedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_ApplicationStatusHistory] PRIMARY KEY ([HistoryId]),
        CONSTRAINT [CK_History_Note] CHECK ([ToStatusId] NOT IN (4, 6) OR ([Note] IS NOT NULL AND LEN(LTRIM(RTRIM([Note]))) > 0)),
        CONSTRAINT [FK_ApplicationStatusHistory_ApplicationStatus_FromStatusId] FOREIGN KEY ([FromStatusId]) REFERENCES [ApplicationStatus] ([StatusId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicationStatusHistory_ApplicationStatus_ToStatusId] FOREIGN KEY ([ToStatusId]) REFERENCES [ApplicationStatus] ([StatusId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicationStatusHistory_Application_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [Application] ([ApplicationId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApplicationStatusHistory_UserAccount_ChangedBy] FOREIGN KEY ([ChangedBy]) REFERENCES [UserAccount] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Enrollment] (
        [EnrollmentId] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [StudentId] nvarchar(20) NOT NULL,
        [EnrolledAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Enrollment] PRIMARY KEY ([EnrollmentId]),
        CONSTRAINT [FK_Enrollment_Application_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [Application] ([ApplicationId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE TABLE [Notification] (
        [NotificationId] int NOT NULL IDENTITY,
        [HistoryId] int NOT NULL,
        [Message] nvarchar(400) NOT NULL,
        [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [EmailStatus] nvarchar(10) NOT NULL DEFAULT N'Pending',
        [EmailSentAt] datetime2 NULL,
        [EmailError] nvarchar(300) NULL,
        CONSTRAINT [PK_Notification] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [CK_Notification_EmailStatus] CHECK ([EmailStatus] IN (N'Pending', N'Sent', N'Failed')),
        CONSTRAINT [FK_Notification_ApplicationStatusHistory_HistoryId] FOREIGN KEY ([HistoryId]) REFERENCES [ApplicationStatusHistory] ([HistoryId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] ON;
    EXEC(N'INSERT INTO [ApplicationStatus] ([StatusId], [StatusName])
    VALUES (CAST(1 AS tinyint), N''Draft''),
    (CAST(2 AS tinyint), N''Submitted''),
    (CAST(3 AS tinyint), N''Under Review''),
    (CAST(4 AS tinyint), N''Returned for Correction''),
    (CAST(5 AS tinyint), N''Approved'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'IsFinal', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] ON;
    EXEC(N'INSERT INTO [ApplicationStatus] ([StatusId], [IsFinal], [StatusName])
    VALUES (CAST(6 AS tinyint), CAST(1 AS bit), N''Rejected'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'IsFinal', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] ON;
    EXEC(N'INSERT INTO [ApplicationStatus] ([StatusId], [StatusName])
    VALUES (CAST(7 AS tinyint), N''Waitlisted'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'IsFinal', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] ON;
    EXEC(N'INSERT INTO [ApplicationStatus] ([StatusId], [IsFinal], [StatusName])
    VALUES (CAST(8 AS tinyint), CAST(1 AS bit), N''Enrolled''),
    (CAST(9 AS tinyint), CAST(1 AS bit), N''Declined'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'StatusId', N'IsFinal', N'StatusName') AND [object_id] = OBJECT_ID(N'[ApplicationStatus]'))
        SET IDENTITY_INSERT [ApplicationStatus] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'DocumentTypeId', N'DocumentName') AND [object_id] = OBJECT_ID(N'[DocumentType]'))
        SET IDENTITY_INSERT [DocumentType] ON;
    EXEC(N'INSERT INTO [DocumentType] ([DocumentTypeId], [DocumentName])
    VALUES (CAST(1 AS smallint), N''Grade 12 certificate''),
    (CAST(2 AS smallint), N''Grade 12 national exam result''),
    (CAST(3 AS smallint), N''National ID copy''),
    (CAST(4 AS smallint), N''Passport size photo'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'DocumentTypeId', N'DocumentName') AND [object_id] = OBJECT_ID(N'[DocumentType]'))
        SET IDENTITY_INSERT [DocumentType] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RegionId', N'RegionName') AND [object_id] = OBJECT_ID(N'[Region]'))
        SET IDENTITY_INSERT [Region] ON;
    EXEC(N'INSERT INTO [Region] ([RegionId], [RegionName])
    VALUES (CAST(1 AS tinyint), N''Addis Ababa''),
    (CAST(2 AS tinyint), N''Afar''),
    (CAST(3 AS tinyint), N''Amhara''),
    (CAST(4 AS tinyint), N''Benishangul-Gumuz''),
    (CAST(5 AS tinyint), N''Central Ethiopia''),
    (CAST(6 AS tinyint), N''Dire Dawa''),
    (CAST(7 AS tinyint), N''Gambela''),
    (CAST(8 AS tinyint), N''Harari''),
    (CAST(9 AS tinyint), N''Oromia''),
    (CAST(10 AS tinyint), N''Sidama''),
    (CAST(11 AS tinyint), N''Somali''),
    (CAST(12 AS tinyint), N''South Ethiopia''),
    (CAST(13 AS tinyint), N''South West Ethiopia Peoples''),
    (CAST(14 AS tinyint), N''Tigray'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RegionId', N'RegionName') AND [object_id] = OBJECT_ID(N'[Region]'))
        SET IDENTITY_INSERT [Region] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'RoleName') AND [object_id] = OBJECT_ID(N'[Role]'))
        SET IDENTITY_INSERT [Role] ON;
    EXEC(N'INSERT INTO [Role] ([RoleId], [RoleName])
    VALUES (CAST(1 AS tinyint), N''Applicant''),
    (CAST(2 AS tinyint), N''Registrar Officer''),
    (CAST(3 AS tinyint), N''Administrator'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'RoleName') AND [object_id] = OBJECT_ID(N'[Role]'))
        SET IDENTITY_INSERT [Role] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'FromStatusId', N'ToStatusId') AND [object_id] = OBJECT_ID(N'[StatusTransition]'))
        SET IDENTITY_INSERT [StatusTransition] ON;
    EXEC(N'INSERT INTO [StatusTransition] ([FromStatusId], [ToStatusId])
    VALUES (CAST(1 AS tinyint), CAST(2 AS tinyint)),
    (CAST(2 AS tinyint), CAST(3 AS tinyint)),
    (CAST(3 AS tinyint), CAST(4 AS tinyint)),
    (CAST(3 AS tinyint), CAST(5 AS tinyint)),
    (CAST(3 AS tinyint), CAST(6 AS tinyint)),
    (CAST(3 AS tinyint), CAST(7 AS tinyint)),
    (CAST(4 AS tinyint), CAST(2 AS tinyint)),
    (CAST(5 AS tinyint), CAST(8 AS tinyint)),
    (CAST(5 AS tinyint), CAST(9 AS tinyint)),
    (CAST(7 AS tinyint), CAST(5 AS tinyint))');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'FromStatusId', N'ToStatusId') AND [object_id] = OBJECT_ID(N'[StatusTransition]'))
        SET IDENTITY_INSERT [StatusTransition] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'RegionId', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zone]'))
        SET IDENTITY_INSERT [Zone] ON;
    EXEC(N'INSERT INTO [Zone] ([ZoneId], [RegionId], [ZoneName])
    VALUES (CAST(1 AS smallint), CAST(1 AS tinyint), N''Arada''),
    (CAST(2 AS smallint), CAST(1 AS tinyint), N''Bole''),
    (CAST(3 AS smallint), CAST(1 AS tinyint), N''Kirkos''),
    (CAST(4 AS smallint), CAST(1 AS tinyint), N''Yeka''),
    (CAST(5 AS smallint), CAST(1 AS tinyint), N''Lideta''),
    (CAST(6 AS smallint), CAST(2 AS tinyint), N''Awsi (Zone 1)''),
    (CAST(7 AS smallint), CAST(2 AS tinyint), N''Kilbati (Zone 2)''),
    (CAST(8 AS smallint), CAST(2 AS tinyint), N''Gabi (Zone 3)''),
    (CAST(9 AS smallint), CAST(3 AS tinyint), N''North Gondar''),
    (CAST(10 AS smallint), CAST(3 AS tinyint), N''South Gondar''),
    (CAST(11 AS smallint), CAST(3 AS tinyint), N''West Gojjam''),
    (CAST(12 AS smallint), CAST(3 AS tinyint), N''East Gojjam''),
    (CAST(13 AS smallint), CAST(3 AS tinyint), N''North Wollo''),
    (CAST(14 AS smallint), CAST(3 AS tinyint), N''South Wollo''),
    (CAST(15 AS smallint), CAST(3 AS tinyint), N''North Shewa''),
    (CAST(16 AS smallint), CAST(4 AS tinyint), N''Assosa''),
    (CAST(17 AS smallint), CAST(4 AS tinyint), N''Kamashi''),
    (CAST(18 AS smallint), CAST(4 AS tinyint), N''Metekel''),
    (CAST(19 AS smallint), CAST(5 AS tinyint), N''Gurage''),
    (CAST(20 AS smallint), CAST(5 AS tinyint), N''Hadiya''),
    (CAST(21 AS smallint), CAST(5 AS tinyint), N''Kembata Tembaro''),
    (CAST(22 AS smallint), CAST(5 AS tinyint), N''Silte''),
    (CAST(23 AS smallint), CAST(6 AS tinyint), N''Dire Dawa Urban''),
    (CAST(24 AS smallint), CAST(6 AS tinyint), N''Dire Dawa Rural''),
    (CAST(25 AS smallint), CAST(7 AS tinyint), N''Agnuak''),
    (CAST(26 AS smallint), CAST(7 AS tinyint), N''Majang''),
    (CAST(27 AS smallint), CAST(7 AS tinyint), N''Nuer''),
    (CAST(28 AS smallint), CAST(8 AS tinyint), N''Harar''),
    (CAST(29 AS smallint), CAST(8 AS tinyint), N''Harari Rural''),
    (CAST(30 AS smallint), CAST(9 AS tinyint), N''East Hararghe''),
    (CAST(31 AS smallint), CAST(9 AS tinyint), N''West Hararghe''),
    (CAST(32 AS smallint), CAST(9 AS tinyint), N''Arsi''),
    (CAST(33 AS smallint), CAST(9 AS tinyint), N''Bale''),
    (CAST(34 AS smallint), CAST(9 AS tinyint), N''East Shewa''),
    (CAST(35 AS smallint), CAST(9 AS tinyint), N''West Shewa''),
    (CAST(36 AS smallint), CAST(9 AS tinyint), N''North Shewa''),
    (CAST(37 AS smallint), CAST(9 AS tinyint), N''Jimma''),
    (CAST(38 AS smallint), CAST(9 AS tinyint), N''Illubabor''),
    (CAST(39 AS smallint), CAST(9 AS tinyint), N''East Wollega''),
    (CAST(40 AS smallint), CAST(9 AS tinyint), N''West Wollega''),
    (CAST(41 AS smallint), CAST(9 AS tinyint), N''Borena''),
    (CAST(42 AS smallint), CAST(9 AS tinyint), N''Guji'');
    INSERT INTO [Zone] ([ZoneId], [RegionId], [ZoneName])
    VALUES (CAST(43 AS smallint), CAST(10 AS tinyint), N''Hawassa''),
    (CAST(44 AS smallint), CAST(10 AS tinyint), N''Sidama''),
    (CAST(45 AS smallint), CAST(11 AS tinyint), N''Sitti''),
    (CAST(46 AS smallint), CAST(11 AS tinyint), N''Fafan''),
    (CAST(47 AS smallint), CAST(11 AS tinyint), N''Jarar''),
    (CAST(48 AS smallint), CAST(11 AS tinyint), N''Nogob''),
    (CAST(49 AS smallint), CAST(11 AS tinyint), N''Shabelle''),
    (CAST(50 AS smallint), CAST(11 AS tinyint), N''Korahe''),
    (CAST(51 AS smallint), CAST(12 AS tinyint), N''Gamo''),
    (CAST(52 AS smallint), CAST(12 AS tinyint), N''Gofa''),
    (CAST(53 AS smallint), CAST(12 AS tinyint), N''Wolayita''),
    (CAST(54 AS smallint), CAST(12 AS tinyint), N''Konso''),
    (CAST(55 AS smallint), CAST(12 AS tinyint), N''South Omo''),
    (CAST(56 AS smallint), CAST(12 AS tinyint), N''Gedeo''),
    (CAST(57 AS smallint), CAST(13 AS tinyint), N''Kaffa''),
    (CAST(58 AS smallint), CAST(13 AS tinyint), N''Sheka''),
    (CAST(59 AS smallint), CAST(13 AS tinyint), N''Bench Sheko''),
    (CAST(60 AS smallint), CAST(13 AS tinyint), N''West Omo''),
    (CAST(61 AS smallint), CAST(13 AS tinyint), N''Dawro''),
    (CAST(62 AS smallint), CAST(14 AS tinyint), N''Central''),
    (CAST(63 AS smallint), CAST(14 AS tinyint), N''Eastern''),
    (CAST(64 AS smallint), CAST(14 AS tinyint), N''North Western''),
    (CAST(65 AS smallint), CAST(14 AS tinyint), N''Southern''),
    (CAST(66 AS smallint), CAST(14 AS tinyint), N''South Eastern''),
    (CAST(67 AS smallint), CAST(14 AS tinyint), N''Western''),
    (CAST(68 AS smallint), CAST(14 AS tinyint), N''Mekelle'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'ZoneId', N'RegionId', N'ZoneName') AND [object_id] = OBJECT_ID(N'[Zone]'))
        SET IDENTITY_INSERT [Zone] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicantProfile_ZoneId] ON [ApplicantProfile] ([ZoneId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Application_IntakeId] ON [Application] ([IntakeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Application_StatusId] ON [Application] ([StatusId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Application_Active] ON [Application] ([ApplicantId], [IntakeId]) WHERE [StatusId] <> 6 AND [StatusId] <> 9');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Application_TrackingNumber] ON [Application] ([TrackingNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationDocument_DocumentTypeId] ON [ApplicationDocument] ([DocumentTypeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationDocument_VerifiedBy] ON [ApplicationDocument] ([VerifiedBy]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ApplicationDocument_Application_DocumentType] ON [ApplicationDocument] ([ApplicationId], [DocumentTypeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ApplicationStatus_StatusName] ON [ApplicationStatus] ([StatusName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationStatusHistory_ApplicationId] ON [ApplicationStatusHistory] ([ApplicationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationStatusHistory_ChangedBy] ON [ApplicationStatusHistory] ([ChangedBy]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationStatusHistory_FromStatusId] ON [ApplicationStatusHistory] ([FromStatusId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApplicationStatusHistory_ToStatusId] ON [ApplicationStatusHistory] ([ToStatusId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Department_DepartmentName] ON [Department] ([DepartmentName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_DocumentType_DocumentName] ON [DocumentType] ([DocumentName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Enrollment_ApplicationId] ON [Enrollment] ([ApplicationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Enrollment_StudentId] ON [Enrollment] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Intake_Program_AcademicYear] ON [Intake] ([ProgramId], [AcademicYear]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Notification_HistoryId] ON [Notification] ([HistoryId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Program_DepartmentId] ON [Program] ([DepartmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Program_ProgramName] ON [Program] ([ProgramName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProgramRequirement_DocumentTypeId] ON [ProgramRequirement] ([DocumentTypeId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Region_RegionName] ON [Region] ([RegionName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Role_RoleName] ON [Role] ([RoleName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StatusTransition_ToStatusId] ON [StatusTransition] ([ToStatusId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserAccount_RoleId] ON [UserAccount] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_UserAccount_Email] ON [UserAccount] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_UserAccount_NationalId] ON [UserAccount] ([NationalId]) WHERE [NationalId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Zone_Region_ZoneName] ON [Zone] ([RegionId], [ZoneName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222163339_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222163339_InitialCreate', N'8.0.34');
END;
GO

COMMIT;
GO

