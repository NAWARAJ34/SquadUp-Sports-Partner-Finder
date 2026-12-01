/* =====================================================================
   SQUADUP - DATA LAYER  |  MANAGEMENT component - Game Management
   12_Games_Table.sql : the Games table (FK to Players)
   Safe to re-run: only created if it does not exist.
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

/* ---------------------------------------------------------------------
   GAMES  (MANAGEMENT component - Game Management)
   --------------------------------------------------------------------- */
IF OBJECT_ID('dbo.Games', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Games
    (
        GameID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Games PRIMARY KEY,
        OrganiserID INT               NOT NULL CONSTRAINT FK_Games_Players REFERENCES dbo.Players (PlayerID),
        Title       NVARCHAR(80)      NOT NULL,
        Sport       NVARCHAR(20)      NOT NULL,
        Venue       NVARCHAR(120)     NOT NULL,
        StartAt     DATETIME2(0)      NOT NULL,   -- date
        EndAt       DATETIME2(0)      NOT NULL,   -- date
        SkillLevel  NVARCHAR(12)      NOT NULL,
        Capacity    INT               NOT NULL,   -- includes the organiser
        Status      NVARCHAR(12)      NOT NULL CONSTRAINT DF_Games_Status DEFAULT ('Draft'),

        CONSTRAINT CK_Games_Sport    CHECK (Sport IN ('Football', 'Basketball', 'Badminton', 'Other')),
        CONSTRAINT CK_Games_Skill    CHECK (SkillLevel IN ('Beginner', 'Mixed', 'Advanced')),
        CONSTRAINT CK_Games_Capacity CHECK (Capacity BETWEEN 2 AND 30),
        CONSTRAINT CK_Games_Times    CHECK (EndAt > StartAt),
        CONSTRAINT CK_Games_Status   CHECK (Status IN ('Draft', 'Open', 'Cancelled', 'Completed'))
    );
END
GO

