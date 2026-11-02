IF TYPE_ID(N'dbo.PersonSyncRow') IS NULL
    EXEC(N'
        CREATE TYPE [dbo].[PersonSyncRow] AS TABLE
        (
            Operation tinyint NOT NULL,
            MobileId nvarchar(64) NOT NULL,
            CoreId nvarchar(64) NULL,
            GenderId nvarchar(64) NULL,
            BloodTypeId nvarchar(64) NULL,
            TitleId nvarchar(64) NULL,
            FirstName nvarchar(256) NULL,
            FatherName nvarchar(256) NULL,
            LastName nvarchar(256) NULL,
            BirthDate date NULL,
            Address nvarchar(512) NULL,
            CountryCode nvarchar(16) NULL,
            PhoneNumber nvarchar(64) NULL,
            EmailAddress nvarchar(256) NULL,
            IsActive bit NULL,
            ProfilePhoto nvarchar(max) NULL
        );
    ');
