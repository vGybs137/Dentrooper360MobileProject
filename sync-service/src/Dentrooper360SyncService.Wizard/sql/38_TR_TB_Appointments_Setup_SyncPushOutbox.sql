SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* TB_Appointments_Setup → provider_working_hours.
   Outbox CoreId is provider plus day (1-Sun), matching the first-sync id.
   IsWorkDay 1→0 is a delete. A day-key change also deletes the previous key. */
IF OBJECT_ID(N'[dbo].[TR_TB_Appointments_Setup_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Appointments_Setup_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_TB_Appointments_Setup_SyncPushOutbox
ON dbo.TB_Appointments_Setup
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'provider_working_hours',
           CASE WHEN ISNULL(i.IsWorkDay, 0) = 0 THEN 2 ELSE 0 END,
           CONVERT(NVARCHAR(20), i.Provider_ID) + N'-' + i.DayName,
           0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.ID = i.ID)
      AND i.Provider_ID IS NOT NULL
      AND i.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat');

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'provider_working_hours',
           2,
           CONVERT(NVARCHAR(20), d.Provider_ID) + N'-' + d.DayName,
           0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.ID = i.ID
    WHERE d.Provider_ID IS NOT NULL
      AND d.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
      AND (
            d.Provider_ID <> i.Provider_ID
            OR ISNULL(d.DayName, N'') <> ISNULL(i.DayName, N'')
          );

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'provider_working_hours', 2, CONVERT(NVARCHAR(20), i.Provider_ID) + N'-' + i.DayName, 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.ID = i.ID
    WHERE ISNULL(d.IsWorkDay, 0) <> 0
      AND ISNULL(i.IsWorkDay, 0) = 0
      AND i.Provider_ID IS NOT NULL
      AND i.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat');

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'provider_working_hours', 1, CONVERT(NVARCHAR(20), i.Provider_ID) + N'-' + i.DayName, 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.ID = i.ID
    WHERE NOT (ISNULL(d.IsWorkDay, 0) <> 0 AND ISNULL(i.IsWorkDay, 0) = 0)
      AND i.Provider_ID IS NOT NULL
      AND i.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat');

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'provider_working_hours', 2, CONVERT(NVARCHAR(20), d.Provider_ID) + N'-' + d.DayName, 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.ID = d.ID)
      AND d.Provider_ID IS NOT NULL
      AND d.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat');
END;
GO
