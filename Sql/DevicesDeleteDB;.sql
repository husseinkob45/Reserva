USE DevicesDB;
GO

IF OBJECT_ID('dbo.DeleteDevice', 'P') IS NOT NULL 
    DROP PROCEDURE dbo.DeleteDevice;
GO

CREATE PROCEDURE dbo.DeleteDevice
    @id INT
AS
BEGIN
    DELETE FROM Devices WHERE Id = @id;
END
GO