/* =====================================================================
   SQUADUP - DATA LAYER  |  ADMIN component - Player Profiles
   14_Admin_PasswordResets_Table.sql : one-time password reset tokens
   Safe to re-run: only created if it does not exist.

   Only a SHA-256 HASH of each reset token is stored, never the token
   itself, so someone reading the table cannot reset a password.
   A token works once (UsedAt) and expires after 30 minutes (ExpiresAt).
   ===================================================================== */

IF OBJECT_ID('dbo.PasswordResets', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResets
    (
        ResetID   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordResets PRIMARY KEY,
        PlayerID  INT               NOT NULL CONSTRAINT FK_PasswordResets_Players REFERENCES dbo.Players (PlayerID),
        TokenHash CHAR(64)          NOT NULL CONSTRAINT UQ_PasswordResets_TokenHash UNIQUE,  -- SHA-256 in hex
        ExpiresAt DATETIME2(0)      NOT NULL,                                                -- UTC
        UsedAt    DATETIME2(0)      NULL                                                     -- UTC, NULL = not used yet
    );
END
GO
