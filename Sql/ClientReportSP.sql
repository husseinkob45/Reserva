USE DevicesDB;
GO

IF OBJECT_ID('dbo.GetDevicesReport', 'P') IS NOT NULL
    DROP PROCEDURE dbo.GetDevicesReport;
GO

CREATE PROCEDURE dbo.GetDevicesReport
AS
BEGIN
    SET NOCOUNT ON;

    -- Part 1: Count RESERVED phone numbers per device
    SELECT 
        d.Name AS Device,
        'Reserved' AS PhoneNumbersStatus,
        COUNT(r.Id) AS NumberOfPhoneNumbers
    FROM Devices d
    INNER JOIN PhoneNumbers p ON d.Id = p.DeviceId
    INNER JOIN Reservations r ON p.Id = r.PhoneNumberId
    WHERE r.EED IS NULL
    GROUP BY d.Name

    UNION ALL

    -- Part 2: Count UNRESERVED phone numbers per device
    SELECT 
        d.Name AS Device,
        'Unreserved' AS PhoneNumbersStatus,
        COUNT(p.Id) AS NumberOfPhoneNumbers
    FROM Devices d
    INNER JOIN PhoneNumbers p ON d.Id = p.DeviceId
    WHERE p.Id NOT IN (SELECT PhoneNumberId FROM Reservations WHERE EED IS NULL)
    GROUP BY d.Name

    ORDER BY Device, PhoneNumbersStatus DESC;
END
GO

-- Test it
EXEC dbo.GetDevicesReport;
GO