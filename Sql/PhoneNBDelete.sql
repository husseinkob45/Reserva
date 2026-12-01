
IF OBJECT_ID('dbo.DeletePhoneNumber', 'P') IS NOT NULL DROP PROCEDURE dbo.DeletePhoneNumber;
GO
CREATE PROCEDURE dbo.DeletePhoneNumber @id INT AS BEGIN DELETE FROM PhoneNumbers WHERE Id = @id; END
GO

SELECT name FROM sys.procedures WHERE name LIKE 'Delete%';
GO