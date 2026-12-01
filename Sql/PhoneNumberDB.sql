USE DevicesDB;
GO

-- ============================================================
-- 1. Create PhoneNumbers table (with foreign key to Devices)
-- ============================================================
IF OBJECT_ID('dbo.PhoneNumbers', 'U') IS NULL
BEGIN
    CREATE TABLE PhoneNumbers (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Number NVARCHAR(50) NOT NULL,
        DeviceId INT NOT NULL,
        CONSTRAINT FK_PhoneNumbers_Devices
            FOREIGN KEY (DeviceId) REFERENCES Devices(Id)
    );
END
GO

SELECT * FROM PhoneNumbers;

-- ============================================================
-- 2. Stored Procedures for PhoneNumbers
-- ============================================================

-- SP: GetAllPhoneNumbers
IF OBJECT_ID('dbo.GetAllPhoneNumbers', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetAllPhoneNumbers;
GO
CREATE PROCEDURE dbo.GetAllPhoneNumbers
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Number, DeviceId FROM PhoneNumbers ORDER BY Id;
END
GO

-- SP: GetPhoneNumberById
IF OBJECT_ID('dbo.GetPhoneNumberById', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetPhoneNumberById;
GO
CREATE PROCEDURE dbo.GetPhoneNumberById
    @id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Number, DeviceId FROM PhoneNumbers WHERE Id = @id;
END
GO

-- SP: AddPhoneNumber
IF OBJECT_ID('dbo.AddPhoneNumber', 'P') IS NOT NULL
    DROP PROCEDURE dbo.AddPhoneNumber;
GO
CREATE PROCEDURE dbo.AddPhoneNumber
    @number NVARCHAR(50),
    @deviceId INT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO PhoneNumbers (Number, DeviceId) VALUES (@number, @deviceId);
    SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

-- SP: UpdatePhoneNumber
IF OBJECT_ID('dbo.UpdatePhoneNumber', 'P') IS NOT NULL
    DROP PROCEDURE dbo.UpdatePhoneNumber;
GO
CREATE PROCEDURE dbo.UpdatePhoneNumber
    @id INT,
    @number NVARCHAR(50),
    @deviceId INT
AS
BEGIN
    UPDATE PhoneNumbers
    SET Number = @number, DeviceId = @deviceId
    WHERE Id = @id;
END
GO

-- SP: DeletePhoneNumber
IF OBJECT_ID('dbo.DeletePhoneNumber', 'P') IS NOT NULL
    DROP PROCEDURE dbo.DeletePhoneNumber;
GO
CREATE PROCEDURE dbo.DeletePhoneNumber
    @id INT
AS
BEGIN
    DELETE FROM PhoneNumbers WHERE Id = @id;
END
GO

-- ============================================================
-- 3. Verify
-- ============================================================
SELECT name FROM sys.tables WHERE name = 'PhoneNumbers';
SELECT name FROM sys.procedures WHERE name LIKE '%PhoneNumber%' ORDER BY name;
GO