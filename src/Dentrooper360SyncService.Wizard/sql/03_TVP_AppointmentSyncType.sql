IF TYPE_ID(N'dbo.AppointmentSyncRow') IS NULL
    EXEC(N'
        CREATE TYPE [dbo].[AppointmentSyncRow] AS TABLE
        (
            Operation tinyint NOT NULL,
            MobileId nvarchar(64) NOT NULL,
            CoreId nvarchar(64) NULL,
            ProviderId nvarchar(64) NULL,
            PatientId nvarchar(64) NULL,
            TypeId nvarchar(64) NULL,
            LocationId nvarchar(64) NULL,
            Subject nvarchar(256) NULL,
            Status nvarchar(64) NULL,
            Description nvarchar(max) NULL,
            StartTime datetime NULL,
            EndTime datetime NULL
        );
    ');
