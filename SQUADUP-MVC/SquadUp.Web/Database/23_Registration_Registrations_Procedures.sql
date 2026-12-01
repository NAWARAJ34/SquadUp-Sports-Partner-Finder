/* =====================================================================
   SQUADUP - DATA LAYER  |  REGISTRATION component - Game Registrations
   23_Registrations_Procedures.sql : view + stored procedures for Registrations
   CREATE OR ALTER = safe to re-run. Naming: sproc_Registrations_<Action>
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

-- Every registration plus the player's name and the game's details
CREATE OR ALTER VIEW dbo.vw_Registrations
AS
SELECT  r.RegistrationID, r.GameID, r.PlayerID, r.JoinedAt, r.Status,
        p.DisplayName AS PlayerName,
        g.Title AS GameTitle, g.Sport, g.Venue, g.StartAt, g.EndAt,
        g.Status AS GameStatus, g.OrganiserID
FROM    dbo.Registrations r
JOIN    dbo.Players p ON p.PlayerID = r.PlayerID
JOIN    dbo.Games   g ON g.GameID   = r.GameID;
GO

-- LIST: every registration for one player (My Games + history)
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_FilterByPlayer
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_Registrations WHERE PlayerID = @PlayerID ORDER BY StartAt DESC;
END
GO

-- LIST: every registration for one game (participant list)
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_FilterByGame
    @GameID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_Registrations WHERE GameID = @GameID ORDER BY JoinedAt;
END
GO

-- FIND: one player's registration for one game
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_FilterByGameAndPlayer
    @GameID   INT,
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_Registrations WHERE GameID = @GameID AND PlayerID = @PlayerID;
END
GO

-- Counts the player's other confirmed games that overlap a time slot.
-- Overlap = new start is before the other end AND new end is after the other start
-- (so back-to-back games are allowed).
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_CountOverlaps
    @PlayerID      INT,
    @StartAt       DATETIME2(0),
    @EndAt         DATETIME2(0),
    @ExcludeGameID INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Total
    FROM   dbo.Registrations r
    JOIN   dbo.Games g ON g.GameID = r.GameID
    WHERE  r.PlayerID = @PlayerID
      AND  r.Status = 'Confirmed'
      AND  g.Status = 'Open'
      AND  g.GameID <> @ExcludeGameID
      AND  @StartAt < g.EndAt AND @EndAt > g.StartAt;
END
GO

-- ADD / REJOIN: takes a place in a game.
-- Everything is re-checked INSIDE one transaction while the game row is LOCKED,
-- so two players cannot take the last place at the same moment.
-- Returns  1 = joined
--         -1 = game full
--         -2 = game not open / already started
--         -3 = player not active
--         -4 = overlaps another confirmed game
--         -5 = already joined
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_Join
    @GameID   INT,
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @Capacity INT, @StartAt DATETIME2(0), @EndAt DATETIME2(0);
    SELECT @Capacity = Capacity, @StartAt = StartAt, @EndAt = EndAt
    FROM   dbo.Games WITH (UPDLOCK, HOLDLOCK)
    WHERE  GameID = @GameID AND Status = 'Open' AND StartAt > SYSUTCDATETIME();

    IF @Capacity IS NULL
    BEGIN
        ROLLBACK TRANSACTION; SELECT -2 AS Result; RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Players WHERE PlayerID = @PlayerID AND IsActive = 1)
    BEGIN
        ROLLBACK TRANSACTION; SELECT -3 AS Result; RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Registrations
                WHERE GameID = @GameID AND PlayerID = @PlayerID AND Status <> 'Cancelled')
    BEGIN
        ROLLBACK TRANSACTION; SELECT -5 AS Result; RETURN;
    END

    IF (SELECT COUNT(*) FROM dbo.Registrations
         WHERE GameID = @GameID AND Status <> 'Cancelled') >= @Capacity
    BEGIN
        ROLLBACK TRANSACTION; SELECT -1 AS Result; RETURN;
    END

    -- Overlap: new start before other end AND new end after other start (back-to-back allowed)
    IF EXISTS (SELECT 1 FROM dbo.Registrations r
               JOIN dbo.Games g ON g.GameID = r.GameID
               WHERE r.PlayerID = @PlayerID AND r.Status = 'Confirmed' AND g.Status = 'Open'
                 AND g.GameID <> @GameID AND @StartAt < g.EndAt AND @EndAt > g.StartAt)
    BEGIN
        ROLLBACK TRANSACTION; SELECT -4 AS Result; RETURN;
    END

    -- Rejoin re-uses the same row (keeps the original JoinedAt); otherwise insert a new row
    IF EXISTS (SELECT 1 FROM dbo.Registrations WHERE GameID = @GameID AND PlayerID = @PlayerID)
        UPDATE dbo.Registrations SET Status = 'Confirmed'
        WHERE  GameID = @GameID AND PlayerID = @PlayerID;
    ELSE
        INSERT INTO dbo.Registrations (GameID, PlayerID, JoinedAt, Status)
        VALUES (@GameID, @PlayerID, SYSUTCDATETIME(), 'Confirmed');

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO

-- LEAVE: Confirmed -> Cancelled (row kept as history)
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_Leave
    @GameID   INT,
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Registrations SET Status = 'Cancelled'
    WHERE  GameID = @GameID AND PlayerID = @PlayerID AND Status = 'Confirmed';
END
GO

-- ATTENDANCE: organiser records Attended / NoShow (or back to Confirmed)
CREATE OR ALTER PROCEDURE dbo.sproc_Registrations_UpdateStatus
    @GameID   INT,
    @PlayerID INT,
    @Status   NVARCHAR(12)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Registrations SET Status = @Status
    WHERE  GameID = @GameID AND PlayerID = @PlayerID AND Status <> 'Cancelled';
END
GO
