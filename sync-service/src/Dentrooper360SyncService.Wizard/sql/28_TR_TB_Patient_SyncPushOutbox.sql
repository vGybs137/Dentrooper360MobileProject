SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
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
