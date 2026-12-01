-- ============================================================
-- Stored Procedures for DevicesDB
-- ============================================================
USE DevicesDB;
GO

-- ============================================================
-- GetAllDevices
-- ============================================================
IF OBJECT_ID('dbo.GetAllDevices', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetAllDevices;
GO
CREATE PROCEDURE dbo.GetAllDevices
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name FROM Devices;
END
GO

-- ============================================================
-- GetDeviceById
-- ============================================================
IF OBJECT_ID('dbo.GetDeviceById', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetDeviceById;
GO
CREATE PROCEDURE dbo.GetDeviceById
    @id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Name FROM Devices WHERE Id = @id;
END
GO

-- ============================================================
-- AddDevice
-- (Fixed: uses SCOPE_IDENTITY() to reliably return the new Id)
-- ============================================================
IF OBJECT_ID('dbo.AddDevice', 'P') IS NOT NULL
    DROP PROCEDURE dbo.AddDevice;
GO
CREATE PROCEDURE dbo.AddDevice
    @name NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Devices (Name) VALUES (@name);
    SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

-- ============================================================
-- UpdateDevice
-- ============================================================
IF OBJECT_ID('dbo.UpdateDevice', 'P') IS NOT NULL
    DROP PROCEDURE dbo.UpdateDevice;
GO
CREATE PROCEDURE dbo.UpdateDevice
    @id INT,
    @name NVARCHAR(100)
AS
BEGIN
   
    UPDATE Devices SET Name = @name WHERE Id = @id;

END
GO