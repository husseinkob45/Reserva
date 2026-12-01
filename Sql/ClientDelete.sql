USE DevicesDB;
GO

-- 1. Drop the old constraint
ALTER TABLE Reservations DROP CONSTRAINT FK_Reservations_Clients;
GO

-- 2. Re-add it with ON DELETE CASCADE
ALTER TABLE Reservations 
ADD CONSTRAINT FK_Reservations_Clients 
FOREIGN KEY (ClientId) REFERENCES Clients(Id) ON DELETE CASCADE;
GO