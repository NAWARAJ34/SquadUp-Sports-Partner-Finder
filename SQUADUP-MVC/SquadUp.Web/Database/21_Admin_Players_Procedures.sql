/* =====================================================================
   SQUADUP - DATA LAYER  |  ADMIN component - Player Profiles
   21_Players_Procedures.sql : stored procedures for the Players table
   CREATE OR ALTER = safe to re-run. Naming: sproc_Players_<Action>
   Run automatically by Data/DatabaseSetup.cs when the website starts
   (files run in name order: 1x tables, then 2x procedures).
   ===================================================================== */

-- LIST: all active players (public fields only - no email or password hash)
CREATE OR ALTER PROCEDURE dbo.sproc_Players_SelectAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PlayerID, DisplayName, PreferredSport, Bio, IsActive
    FROM   dbo.Players
    WHERE  IsActive = 1
    ORDER BY DisplayName;
END
GO

-- FILTER: active players by part of their name and/or preferred sport
CREATE OR ALTER PROCEDURE dbo.sproc_Players_FilterByNameAndSport
    @DisplayName NVARCHAR(50) = '',
    @Sport       NVARCHAR(20) = ''
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PlayerID, DisplayName, PreferredSport, Bio, IsActive
    FROM   dbo.Players
    WHERE  IsActive = 1
      AND  (@DisplayName = '' OR DisplayName LIKE '%' + @DisplayName + '%')
      AND  (@Sport = '' OR PreferredSport = @Sport)
    ORDER BY DisplayName;
END
GO

-- FIND: one player by primary key (used for the player's OWN profile)
CREATE OR ALTER PROCEDURE dbo.sproc_Players_FilterByPlayerID
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PlayerID, DisplayName, Email, PasswordHash, PreferredSport, Bio, IsActive
    FROM   dbo.Players
    WHERE  PlayerID = @PlayerID;
END
GO

-- FIND: one player by email (used for sign-in and duplicate checks)
CREATE OR ALTER PROCEDURE dbo.sproc_Players_FilterByEmail
    @Email NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PlayerID, DisplayName, Email, PasswordHash, PreferredSport, Bio, IsActive
    FROM   dbo.Players
    WHERE  Email = @Email;
END
GO

-- ADD: returns the new PlayerID
CREATE OR ALTER PROCEDURE dbo.sproc_Players_Insert
    @DisplayName    NVARCHAR(50),
    @Email          NVARCHAR(150),
    @PasswordHash   NVARCHAR(255),
    @PreferredSport NVARCHAR(20),
    @Bio            NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Players (DisplayName, Email, PasswordHash, PreferredSport, Bio, IsActive)
    VALUES (@DisplayName, LOWER(@Email), @PasswordHash, NULLIF(@PreferredSport, ''), NULLIF(@Bio, ''), 1);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS PlayerID;
END
GO

-- EDIT / UPDATE: profile details (password is not changed here)
CREATE OR ALTER PROCEDURE dbo.sproc_Players_Update
    @PlayerID       INT,
    @DisplayName    NVARCHAR(50),
    @Email          NVARCHAR(150),
    @PreferredSport NVARCHAR(20),
    @Bio            NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Players
    SET    DisplayName    = @DisplayName,
           Email          = LOWER(@Email),
           PreferredSport = NULLIF(@PreferredSport, ''),
           Bio            = NULLIF(@Bio, '')
    WHERE  PlayerID = @PlayerID;
END
GO

-- Counts future games the player hosts or has joined (must be 0 before deactivating)
CREATE OR ALTER PROCEDURE dbo.sproc_Players_CountUpcomingCommitments
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM dbo.Games
          WHERE OrganiserID = @PlayerID AND Status IN ('Draft', 'Open') AND EndAt > SYSUTCDATETIME())
      + (SELECT COUNT(*) FROM dbo.Registrations r
          JOIN dbo.Games g ON g.GameID = r.GameID
          WHERE r.PlayerID = @PlayerID AND r.Status = 'Confirmed'
            AND g.Status = 'Open' AND g.EndAt > SYSUTCDATETIME())
      AS Total;
END
GO

-- DEACTIVATE: keeps history but blocks sign-in
CREATE OR ALTER PROCEDURE dbo.sproc_Players_Deactivate
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Players SET IsActive = 0 WHERE PlayerID = @PlayerID;
END
GO

-- DELETE: only allowed when no game or registration refers to the player.
-- (Any password reset tokens for the player are removed first.)
-- Returns 1 if deleted, 0 if the player has history.
CREATE OR ALTER PROCEDURE dbo.sproc_Players_Delete
    @PlayerID INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.Games WHERE OrganiserID = @PlayerID)
       AND NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE PlayerID = @PlayerID)
        DELETE FROM dbo.PasswordResets WHERE PlayerID = @PlayerID;

    DELETE FROM dbo.Players
    WHERE  PlayerID = @PlayerID
      AND  NOT EXISTS (SELECT 1 FROM dbo.Games         WHERE OrganiserID = @PlayerID)
      AND  NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE PlayerID    = @PlayerID);

    SELECT @@ROWCOUNT AS Result;
END
GO

/* =====================================================================
   PASSWORD CHANGE AND RESET  (ADMIN component)
   ===================================================================== */

-- CHANGE PASSWORD: stores a new salted hash for the player
CREATE OR ALTER PROCEDURE dbo.sproc_Players_UpdatePassword
    @PlayerID     INT,
    @PasswordHash NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Players SET PasswordHash = @PasswordHash WHERE PlayerID = @PlayerID;
END
GO

-- FORGOT PASSWORD: saves a new reset token (hash only) and cancels older unused ones
CREATE OR ALTER PROCEDURE dbo.sproc_PasswordResets_Insert
    @PlayerID  INT,
    @TokenHash CHAR(64),
    @ExpiresAt DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    -- Only the newest link works
    UPDATE dbo.PasswordResets SET UsedAt = SYSUTCDATETIME()
    WHERE  PlayerID = @PlayerID AND UsedAt IS NULL;

    INSERT INTO dbo.PasswordResets (PlayerID, TokenHash, ExpiresAt)
    VALUES (@PlayerID, @TokenHash, @ExpiresAt);
    COMMIT TRANSACTION;
END
GO

-- RESET PASSWORD (check): returns the PlayerID if the token is unused, not expired
-- and belongs to an active player; otherwise returns 0
CREATE OR ALTER PROCEDURE dbo.sproc_PasswordResets_FindValid
    @TokenHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ISNULL((SELECT TOP 1 r.PlayerID
                   FROM   dbo.PasswordResets r
                   JOIN   dbo.Players p ON p.PlayerID = r.PlayerID
                   WHERE  r.TokenHash = @TokenHash
                     AND  r.UsedAt IS NULL
                     AND  r.ExpiresAt > SYSUTCDATETIME()
                     AND  p.IsActive = 1), 0) AS PlayerID;
END
GO

-- RESET PASSWORD (use): sets the new password and marks the token used, in ONE transaction.
-- Returns 1 = password changed, 0 = token invalid / used / expired
CREATE OR ALTER PROCEDURE dbo.sproc_PasswordResets_Use
    @TokenHash    CHAR(64),
    @PasswordHash NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    DECLARE @PlayerID INT;
    SELECT @PlayerID = r.PlayerID
    FROM   dbo.PasswordResets r WITH (UPDLOCK, HOLDLOCK)
    JOIN   dbo.Players p ON p.PlayerID = r.PlayerID
    WHERE  r.TokenHash = @TokenHash
      AND  r.UsedAt IS NULL
      AND  r.ExpiresAt > SYSUTCDATETIME()
      AND  p.IsActive = 1;

    IF @PlayerID IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 0 AS Result;
        RETURN;
    END

    UPDATE dbo.Players        SET PasswordHash = @PasswordHash WHERE PlayerID = @PlayerID;
    UPDATE dbo.PasswordResets SET UsedAt = SYSUTCDATETIME()     WHERE TokenHash = @TokenHash;

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO
