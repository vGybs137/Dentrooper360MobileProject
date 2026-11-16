SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* RT_Status → service_statuses. Treatment status, not AC_RT_STATUS. */
IF OBJECT_ID(N'[dbo].[TR_AC_RT_STATUS_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_AC_RT_STATUS_SyncPushOutbox;
GO
IF OBJECT_ID(N'[dbo].[TR_RT_Status_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_RT_Status_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_RT_Status_SyncPushOutbox
ON dbo.RT_Status
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'service_statuses', 0, CONVERT(NVARCHAR(150), i.Code), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Code = i.Code);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'service_statuses', 1, CONVERT(NVARCHAR(150), i.Code), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Code = i.Code;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'service_statuses', 2, CONVERT(NVARCHAR(150), d.Code), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Code = d.Code);
END;
GO
