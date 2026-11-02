IF TYPE_ID(N'dbo.PatientSyncRow') IS NULL
    EXEC(N'
        CREATE TYPE [dbo].[PatientSyncRow] AS TABLE
        (
            Operation tinyint NOT NULL,
            MobileId nvarchar(64) NOT NULL,
            CoreId nvarchar(64) NULL,
            CreatedAt datetimeoffset NULL,
            UpdatedAt datetimeoffset NULL,
            DeletedAt datetimeoffset NULL,
            PersonId nvarchar(64) NULL,
            CurrencyId nvarchar(64) NULL,
            IsVip bit NULL,
            FileDate datetimeoffset NULL,
            ReferralSource nvarchar(256) NULL,
            Balance int NULL
        );
    ')
