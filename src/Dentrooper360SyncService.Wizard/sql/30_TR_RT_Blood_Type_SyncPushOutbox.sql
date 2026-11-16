SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* RT_Blood_Type → blood_types */
IF OBJECT_ID(N'[dbo].[TR_RT_Blood_Type_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_RT_Blood_Type_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_RT_Blood_Type_SyncPushOutbox
ON dbo.RT_Blood_Type
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'blood_types', 0, CONVERT(NVARCHAR(150), i.Code), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Code = i.Code);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'blood_types', 1, CONVERT(NVARCHAR(150), i.Code), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Code = i.Code;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'blood_types', 2, CONVERT(NVARCHAR(150), d.Code), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Code = d.Code);
END;
GO
