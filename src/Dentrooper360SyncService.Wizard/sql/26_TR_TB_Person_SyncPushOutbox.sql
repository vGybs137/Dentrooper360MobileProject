SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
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
