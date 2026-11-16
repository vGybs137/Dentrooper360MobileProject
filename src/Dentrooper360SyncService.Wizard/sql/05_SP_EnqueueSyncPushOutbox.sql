/*
    Dentrooper360 — insert one pending row into the Core push outbox.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_EnqueueSyncPushOutbox]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_EnqueueSyncPushOutbox] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_EnqueueSyncPushOutbox
    @TableName NVARCHAR(64),
    @Operation TINYINT,
    @CoreId    NVARCHAR(150),
    @MobileId  NVARCHAR(64) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    IF @TableName IS NULL
       OR NULLIF(LTRIM(RTRIM(@TableName)), N'') IS NULL
       OR @Operation NOT IN (0, 1, 2)
       OR @CoreId IS NULL
       OR NULLIF(LTRIM(RTRIM(@CoreId)), N'') IS NULL
    BEGIN
        RETURN;
    END;

    INSERT dbo.TB_SyncPushOutbox
    (
        TableName,
        Operation,
        CoreId,
        MobileId,
        Status
    )
    VALUES
    (
        LTRIM(RTRIM(@TableName)),
        @Operation,
        LTRIM(RTRIM(@CoreId)),
        NULLIF(LTRIM(RTRIM(@MobileId)), N''),
        0
    );
END;
GO
