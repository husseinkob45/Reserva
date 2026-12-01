USE DevicesDB;
GO

IF OBJECT_ID('dbo.Devices', 'U') IS NULL
BEGIN
    CREATE TABLE Devices (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(100) NOT NULL
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM Devices)
BEGIN
    INSERT INTO Devices (Name) VALUES 
        ('Router'), 
        ('Switch'), 
        ('Firewall'), 
        ('Access Point');
END
GO

SELECT * FROM Devices;
GO