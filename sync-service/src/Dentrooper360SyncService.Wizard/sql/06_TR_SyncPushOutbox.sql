/*
    Dentrooper360 — push outbox triggers for confirmed Core tables (slice 2a).
    Tables: TB_Location, TB_Person, TB_Provider, TB_Patient, TB_Appointments.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/*-------------------- TB_Location --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Location_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Location_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Location_SyncPushOutbox
ON dbo.TB_Location
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    DECLARE @Operation TINYINT;

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 0;
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 1;
    ELSE
        SET @Operation = 2;

    IF @Operation IN (0, 1)
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'locations', @Operation, CONVERT(NVARCHAR(150), i.Location_ID), 0
        FROM inserted AS i;
    END
    ELSE
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'locations', 2, CONVERT(NVARCHAR(150), d.Location_ID), 0
        FROM deleted AS d;
    END
END;
GO

/*-------------------- TB_Person --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Person_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Person_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Person_SyncPushOutbox
ON dbo.TB_Person
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    -- INSERT
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'persons',
        0,
        CONVERT(NVARCHAR(150), i.Person_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Person_ID = i.Person_ID);

    -- UPDATE → soft delete when Active becomes 0
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'persons',
        2,
        CONVERT(NVARCHAR(150), i.Person_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Person_ID = i.Person_ID
    WHERE ISNULL(d.Active, 1) <> 0
      AND ISNULL(i.Active, 1) = 0;

    -- UPDATE → normal update while remaining active
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'persons',
        1,
        CONVERT(NVARCHAR(150), i.Person_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Person_ID = i.Person_ID
    WHERE NOT (ISNULL(d.Active, 1) <> 0 AND ISNULL(i.Active, 1) = 0);

    -- Hard DELETE
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'persons',
        2,
        CONVERT(NVARCHAR(150), d.Person_ID),
        NULLIF(LTRIM(RTRIM(d.SourceID)), N''),
        0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Person_ID = d.Person_ID);
END;
GO

/*-------------------- TB_Provider --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Provider_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Provider_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Provider_SyncPushOutbox
ON dbo.TB_Provider
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    DECLARE @Operation TINYINT;

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 0;
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 1;
    ELSE
        SET @Operation = 2;

    IF @Operation IN (0, 1)
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'providers', @Operation, CONVERT(NVARCHAR(150), i.Provider_ID), 0
        FROM inserted AS i;
    END
    ELSE
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'providers', 2, CONVERT(NVARCHAR(150), d.Provider_ID), 0
        FROM deleted AS d;
    END
END;
GO

/*-------------------- TB_Patient --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Patient_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Patient_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Patient_SyncPushOutbox
ON dbo.TB_Patient
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'patients',
        0,
        CONVERT(NVARCHAR(150), i.Patient_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Patient_ID = i.Patient_ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'patients',
        2,
        CONVERT(NVARCHAR(150), i.Patient_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Patient_ID = i.Patient_ID
    WHERE ISNULL(d.Active, 1) <> 0
      AND ISNULL(i.Active, 1) = 0;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'patients',
        1,
        CONVERT(NVARCHAR(150), i.Patient_ID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Patient_ID = i.Patient_ID
    WHERE NOT (ISNULL(d.Active, 1) <> 0 AND ISNULL(i.Active, 1) = 0);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'patients',
        2,
        CONVERT(NVARCHAR(150), d.Patient_ID),
        NULLIF(LTRIM(RTRIM(d.SourceID)), N''),
        0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Patient_ID = d.Patient_ID);
END;
GO

/*-------------------- TB_Appointments --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Appointments_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Appointments_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Appointments_SyncPushOutbox
ON dbo.TB_Appointments
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'appointments',
        0,
        CONVERT(NVARCHAR(150), i.AppointmentsID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.AppointmentsID = i.AppointmentsID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'appointments',
        2,
        CONVERT(NVARCHAR(150), i.AppointmentsID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.AppointmentsID = i.AppointmentsID
    WHERE ISNULL(d.Status, '') <> 'Deleted'
      AND ISNULL(i.Status, '') = 'Deleted';

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'appointments',
        1,
        CONVERT(NVARCHAR(150), i.AppointmentsID),
        NULLIF(LTRIM(RTRIM(i.SourceID)), N''),
        0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.AppointmentsID = i.AppointmentsID
    WHERE NOT (ISNULL(d.Status, '') <> 'Deleted' AND ISNULL(i.Status, '') = 'Deleted');

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, MobileId, Status)
    SELECT
        N'appointments',
        2,
        CONVERT(NVARCHAR(150), d.AppointmentsID),
        NULLIF(LTRIM(RTRIM(d.SourceID)), N''),
        0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.AppointmentsID = d.AppointmentsID);
END;
GO
