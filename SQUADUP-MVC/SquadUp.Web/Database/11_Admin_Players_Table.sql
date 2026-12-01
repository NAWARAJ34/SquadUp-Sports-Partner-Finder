/* =====================================================================
   SQUADUP - DATA LAYER  |  ADMIN component - Player Profiles
   11_Players_Table.sql : the Players table
   Safe to re-run: only created if it does not exist.
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

/* ---------------------------------------------------------------------
   PLAYERS  (ADMIN component - Player Profiles)
   --------------------------------------------------------------------- */
IF OBJECT_ID('dbo.Players', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Players
    (
        PlayerID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Players PRIMARY KEY,  -- numeric
        DisplayName    NVARCHAR(50)      NOT NULL,                                     -- string
        Email          NVARCHAR(150)     NOT NULL CONSTRAINT UQ_Players_Email UNIQUE,  -- string
        PasswordHash   NVARCHAR(255)     NOT NULL,                                     -- string (never plain text)
        PreferredSport NVARCHAR(20)      NULL,                                         -- string (optional)
        Bio            NVARCHAR(300)     NULL,                                         -- string (optional)
        IsActive       BIT               NOT NULL CONSTRAINT DF_Players_IsActive DEFAULT (1), -- boolean

        CONSTRAINT CK_Players_Sport CHECK (PreferredSport IS NULL
                   OR PreferredSport IN ('Football', 'Basketball', 'Badminton', 'Other'))
    );
END
GO

