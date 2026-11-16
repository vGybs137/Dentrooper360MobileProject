SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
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
