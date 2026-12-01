USE DevicesDB;
GO

-- 1. Delete Device
IF OBJECT_ID('dbo.DeleteDevice', 'P') IS NOT NULL DROP PROCEDURE dbo.DeleteDevice;
GO
CREATE PROCEDURE dbo.DeleteDevice @id INT
AS
BEGIN
    DELETE FROM Devices WHERE Id = @id;
END
GO

-- 2. Delete Client
IF OBJECT_ID('dbo.DeleteClient', 'P') IS NOT NULL DROP PROCEDURE dbo.DeleteClient;
GO
CREATE PROCEDURE dbo.DeleteClient @id INT
AS
BEGIN
    DELETE FROM Clients WHERE Id = @id;
END
GO

-- 3. Delete Phone Number
IF OBJECT_ID('dbo.DeletePhoneNumber', 'P') IS NOT NULL DROP PROCEDURE dbo.DeletePhoneNumber;
GO
CREATE PROCEDURE dbo.DeletePhoneNumber @id INT
AS
BEGIN
    DELETE FROM PhoneNumbers WHERE Id = @id;
END
GO

-- Verify
SELECT name FROM sys.procedures WHERE name LIKE 'Delete%' ORDER BY name;
GOdo