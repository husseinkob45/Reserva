USE DevicesDB;
GO

-- ============================================================
-- Create Clients table
-- ============================================================
IF OBJECT_ID('dbo.Clients', 'U') IS NULL
BEGIN
    CREATE TABLE Clients (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(100) NOT NULL,
        Type INT NOT NULL,               -- 0 = Individual, 1 = Organization
        BirthDate DATETIME NULL          -- NULL for Organizations
    );
END
GO

-- ============================================================
-- SP 1: GetAllClients
-- ============================================================
IF OBJECT_ID('dbo.GetAllClients', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetAllClients;
GO
CREATE PROCEDURE dbo.GetAllClients
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name, Type, BirthDate FROM Clients ORDER BY Id;
END
GO

-- ============================================================
-- SP 2: GetClientById
-- ============================================================
IF OBJECT_ID('dbo.GetClientById', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetClientById;
GO
CREATE PROCEDURE dbo.GetClientById
    @id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name, Type, BirthDate FROM Clients WHERE Id = @id;
END
GO

-- ============================================================
-- SP 3: AddClient
-- ============================================================
IF OBJECT_ID('dbo.AddClient', 'P') IS NOT NULL
    DROP PROCEDURE dbo.AddClient;
GO
CREATE PROCEDURE dbo.AddClient
    @name NVARCHAR(100),
    @type INT,
    @birthDate DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Clients (Name, Type, BirthDate) VALUES (@name, @type, @birthDate);
    SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

-- ============================================================
-- SP 4: UpdateClient
-- ============================================================
IF OBJECT_ID('dbo.UpdateClient', 'P') IS NOT NULL
    DROP PROCEDURE dbo.UpdateClient;
GO
CREATE PROCEDURE dbo.UpdateClient
    @id INT,
    @name NVARCHAR(100),
    @type INT,
    @birthDate DATETIME = NULL
AS
BEGIN
    UPDATE Clients
    SET Name = @name, Type = @type, BirthDate = @birthDate
    WHERE Id = @id;
END
GO

-- ============================================================
-- Verify
-- ============================================================
SELECT name FROM sys.tables WHERE name = 'Clients';
SELECT name FROM sys.procedures WHERE name LIKE '%Client%' ORDER BY name;
GO