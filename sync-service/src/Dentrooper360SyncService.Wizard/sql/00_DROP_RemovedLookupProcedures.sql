/*
    Blood types, genders, and titles are seeded in the clinic database
    and shared by every clinic.
    Drop the Core push and first-sync procedures, and the outbox triggers
    that only existed to feed those procedures.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushBloodTypes]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_ClaimPushBloodTypes;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushGenders]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_ClaimPushGenders;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushTitles]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_ClaimPushTitles;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncBloodTypes]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_FirstSyncBloodTypes;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncGenders]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_FirstSyncGenders;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncTitles]', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_FirstSyncTitles;
GO

IF OBJECT_ID(N'[dbo].[TR_RT_Blood_Type_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_RT_Blood_Type_SyncPushOutbox;
GO

IF OBJECT_ID(N'[dbo].[TR_RT_Gender_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_RT_Gender_SyncPushOutbox;
GO

IF OBJECT_ID(N'[dbo].[TR_RT_Title_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_RT_Title_SyncPushOutbox;
GO
