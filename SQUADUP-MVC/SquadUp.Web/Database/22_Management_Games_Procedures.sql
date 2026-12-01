/* =====================================================================
   SQUADUP - DATA LAYER  |  MANAGEMENT component - Game Management
   22_Games_Procedures.sql : stored procedures for the Games table
   CREATE OR ALTER = safe to re-run. Naming: sproc_Games_<Action>
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

-- FIND: one game by primary key
CREATE OR ALTER PROCEDURE dbo.sproc_Games_FilterByGameID
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  g.GameID, g.OrganiserID, p.DisplayName AS OrganiserName,
            g.Title, g.Sport, g.Venue, g.StartAt, g.EndAt,
            g.SkillLevel, g.Capacity, g.Status,
            -- places taken (Registrations table belongs to the Registration component)
            (SELECT COUNT(*) FROM dbo.Registrations r
              WHERE r.GameID = g.GameID AND r.Status <> 'Cancelled') AS Occupancy
    FROM    dbo.Games g
    JOIN    dbo.Players p ON p.PlayerID = g.OrganiserID
    WHERE   g.GameID = @GameID;
END
GO

-- LIST + FILTER: future Open games, filtered by sport, skill, date and text search.
-- Times are stored in UTC; the C# layer turns the chosen local date into a UTC range.
CREATE OR ALTER PROCEDURE dbo.sproc_Games_FilterUpcoming
    @Sport      NVARCHAR(20) = '',
    @SkillLevel NVARCHAR(12) = '',
    @FromUtc    DATETIME2(0) = NULL,
    @ToUtc      DATETIME2(0) = NULL,
    @Search     NVARCHAR(80) = ''
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  g.GameID, g.OrganiserID, p.DisplayName AS OrganiserName,
            g.Title, g.Sport, g.Venue, g.StartAt, g.EndAt,
            g.SkillLevel, g.Capacity, g.Status,
            -- places taken (Registrations table belongs to the Registration component)
            (SELECT COUNT(*) FROM dbo.Registrations r
              WHERE r.GameID = g.GameID AND r.Status <> 'Cancelled') AS Occupancy
    FROM    dbo.Games g
    JOIN    dbo.Players p ON p.PlayerID = g.OrganiserID
    WHERE   g.Status = 'Open'
      AND   g.StartAt > SYSUTCDATETIME()
      AND   (@Sport = ''      OR g.Sport = @Sport)
      AND   (@SkillLevel = '' OR g.SkillLevel = @SkillLevel)
      AND   (@FromUtc IS NULL OR (g.StartAt >= @FromUtc AND g.StartAt < @ToUtc))
      AND   (@Search = ''     OR g.Title LIKE '%' + @Search + '%' OR g.Venue LIKE '%' + @Search + '%')
    ORDER BY g.StartAt;
END
GO

-- LIST: all games hosted by one organiser (any status)
CREATE OR ALTER PROCEDURE dbo.sproc_Games_FilterByOrganiser
    @OrganiserID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  g.GameID, g.OrganiserID, p.DisplayName AS OrganiserName,
            g.Title, g.Sport, g.Venue, g.StartAt, g.EndAt,
            g.SkillLevel, g.Capacity, g.Status,
            -- places taken (Registrations table belongs to the Registration component)
            (SELECT COUNT(*) FROM dbo.Registrations r
              WHERE r.GameID = g.GameID AND r.Status <> 'Cancelled') AS Occupancy
    FROM    dbo.Games g
    JOIN    dbo.Players p ON p.PlayerID = g.OrganiserID
    WHERE   g.OrganiserID = @OrganiserID
    ORDER BY g.StartAt DESC;
END
GO

-- ADD: new games always start as Draft. Returns the new GameID.
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Insert
    @OrganiserID INT,
    @Title       NVARCHAR(80),
    @Sport       NVARCHAR(20),
    @Venue       NVARCHAR(120),
    @StartAt     DATETIME2(0),
    @EndAt       DATETIME2(0),
    @SkillLevel  NVARCHAR(12),
    @Capacity    INT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Games (OrganiserID, Title, Sport, Venue, StartAt, EndAt, SkillLevel, Capacity, Status)
    VALUES (@OrganiserID, @Title, @Sport, @Venue, @StartAt, @EndAt, @SkillLevel, @Capacity, 'Draft');

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS GameID;
END
GO

-- EDIT / UPDATE: game details (status is changed by Publish/Cancel/Complete)
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Update
    @GameID     INT,
    @Title      NVARCHAR(80),
    @Sport      NVARCHAR(20),
    @Venue      NVARCHAR(120),
    @StartAt    DATETIME2(0),
    @EndAt      DATETIME2(0),
    @SkillLevel NVARCHAR(12),
    @Capacity   INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Games
    SET    Title = @Title, Sport = @Sport, Venue = @Venue,
           StartAt = @StartAt, EndAt = @EndAt,
           SkillLevel = @SkillLevel, Capacity = @Capacity
    WHERE  GameID = @GameID;
END
GO

-- DELETE: only an unused Draft can be deleted. Returns 1 if deleted, 0 if not.
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Delete
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Games
    WHERE  GameID = @GameID
      AND  Status = 'Draft'
      AND  NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE GameID = @GameID);

    SELECT @@ROWCOUNT AS Result;
END
GO

-- PUBLISH: Draft -> Open and reserve the organiser's seat, in ONE transaction.
-- Returns 1 if published, 0 if the game was not a Draft.
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Publish
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- any error rolls the whole transaction back

    BEGIN TRANSACTION;

    DECLARE @OrganiserID INT;
    SELECT @OrganiserID = OrganiserID
    FROM   dbo.Games WITH (UPDLOCK, HOLDLOCK)
    WHERE  GameID = @GameID AND Status = 'Draft';

    IF @OrganiserID IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 0 AS Result;
        RETURN;
    END

    UPDATE dbo.Games SET Status = 'Open' WHERE GameID = @GameID;

    -- The organiser always takes one place (never duplicated)
    IF EXISTS (SELECT 1 FROM dbo.Registrations WHERE GameID = @GameID AND PlayerID = @OrganiserID)
        UPDATE dbo.Registrations SET Status = 'Confirmed'
        WHERE  GameID = @GameID AND PlayerID = @OrganiserID;
    ELSE
        INSERT INTO dbo.Registrations (GameID, PlayerID, JoinedAt, Status)
        VALUES (@GameID, @OrganiserID, SYSUTCDATETIME(), 'Confirmed');

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO

-- CANCEL: game and all its active registrations, in ONE transaction
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Cancel
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    UPDATE dbo.Games         SET Status = 'Cancelled' WHERE GameID = @GameID AND Status IN ('Draft', 'Open');
    UPDATE dbo.Registrations SET Status = 'Cancelled' WHERE GameID = @GameID AND Status = 'Confirmed';
    COMMIT TRANSACTION;
END
GO

-- COMPLETE: an Open game that has ended
CREATE OR ALTER PROCEDURE dbo.sproc_Games_Complete
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Games SET Status = 'Completed'
    WHERE  GameID = @GameID AND Status = 'Open' AND EndAt <= SYSUTCDATETIME();
END
GO

-- Counts participants who would end up double-booked if this game moved to a new time
CREATE OR ALTER PROCEDURE dbo.sproc_Games_CountParticipantOverlaps
    @GameID  INT,
    @StartAt DATETIME2(0),
    @EndAt   DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Total
    FROM   dbo.Registrations mine
    JOIN   dbo.Registrations other ON other.PlayerID = mine.PlayerID AND other.GameID <> mine.GameID
    JOIN   dbo.Games g             ON g.GameID = other.GameID
    WHERE  mine.GameID = @GameID
      AND  mine.Status = 'Confirmed'
      AND  other.Status = 'Confirmed'
      AND  g.Status = 'Open'
      AND  @StartAt < g.EndAt AND @EndAt > g.StartAt;
END
GO

-- Counts the organiser's confirmed games that overlap this game's time
-- (checked before publishing, because publishing reserves the organiser a place)
CREATE OR ALTER PROCEDURE dbo.sproc_Games_CountOrganiserOverlaps
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Total
    FROM   dbo.Games me
    JOIN   dbo.Registrations r ON r.PlayerID = me.OrganiserID AND r.Status = 'Confirmed'
    JOIN   dbo.Games other     ON other.GameID = r.GameID AND other.Status = 'Open'
    WHERE  me.GameID = @GameID
      AND  other.GameID <> me.GameID
      AND  me.StartAt < other.EndAt AND me.EndAt > other.StartAt;
END
GO
