USE [DevicesDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_Users PRIMARY KEY,
        Username NVARCHAR(128) NOT NULL
            CONSTRAINT UQ_Users_Username UNIQUE,
        PasswordHash NVARCHAR(64) NOT NULL
    );
END

-- Run locally with a username and a 64-character hexadecimal password hash supplied as SQL parameters.
IF @Username IS NULL OR LEN(@Username) = 0 OR LEN(@Username) > 128
    THROW 50001, 'Supply an administrator username.', 1;
IF @PasswordHash IS NULL OR LEN(@PasswordHash) <> 64 OR @PasswordHash LIKE '%[^0-9A-Fa-f]%'
    THROW 50002, 'Supply a valid password hash.', 1;
INSERT INTO dbo.Users (Username, PasswordHash) VALUES (@Username, @PasswordHash);
