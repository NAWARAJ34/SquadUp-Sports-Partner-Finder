/* =====================================================================
   SQUADUP - DATA LAYER  |  REGISTRATION component - Game Registrations
   13_Registrations_Table.sql : the Registrations table (FK to Games and Players)
   Safe to re-run: only created if it does not exist.
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

/* ---------------------------------------------------------------------
   REGISTRATIONS  (REGISTRATION component - Game Registrations)
   One row per player per game. Leaving a game sets Status = 'Cancelled'
   (the row is kept as history). Rejoining updates the same row.
   --------------------------------------------------------------------- */
IF OBJECT_ID('dbo.Registrations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Registrations
    (
        RegistrationID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Registrations PRIMARY KEY,
        GameID         INT               NOT NULL CONSTRAINT FK_Registrations_Games   REFERENCES dbo.Games (GameID),
        PlayerID       INT               NOT NULL CONSTRAINT FK_Registrations_Players REFERENCES dbo.Players (PlayerID),
        JoinedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Registrations_JoinedAt DEFAULT (SYSUTCDATETIME()),
        Status         NVARCHAR(12)      NOT NULL,

        CONSTRAINT UQ_Registrations_GamePlayer UNIQUE (GameID, PlayerID),
        CONSTRAINT CK_Registrations_Status CHECK (Status IN ('Confirmed', 'Cancelled', 'Attended', 'NoShow'))
    );
END
GO
