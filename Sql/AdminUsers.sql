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
select * from dbo.Users;