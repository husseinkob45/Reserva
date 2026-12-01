using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public enum PhoneNumberDeleteResult
{
    NotFound,
    ActiveReservation,
    Deleted
}

public static class PhoneNumberStore
{
    public static List<PhoneNumber> GetAll()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetAllPhoneNumbers",
            PhoneNumberMapper.Map
        );
    }

    public static PhoneNumber? GetById(int id)
    {
        var results = SqlHelper.StoredProcedureQuery(
            "GetPhoneNumberById",
            PhoneNumberMapper.Map,
            new SqlParameter("@id", id)
        );
        return results.FirstOrDefault();
    }

    public static PhoneNumber Add(string number, int deviceId)
    {
        var newId = (int)SqlHelper.StoredProcedureScalar(
            "AddPhoneNumber",
            new SqlParameter("@number", number),
            new SqlParameter("@deviceId", deviceId)
        )!;

        return new PhoneNumber
        {
            Id = newId,
            Number = number,
            DeviceId = deviceId
        };
    }

    public static bool Update(int id, string number, int deviceId)
    {
        var rows = SqlHelper.StoredProcedureExecute(
            "UpdatePhoneNumber",
            new SqlParameter("@id", id),
            new SqlParameter("@number", number),
            new SqlParameter("@deviceId", deviceId)
        );
        return rows > 0;
    }

    public static PhoneNumberDeleteResult Delete(int id)
    {
        var result = SqlHelper.Scalar(
            """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @deleteResult INT = 0;
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.PhoneNumbers WHERE Id = @id)
                BEGIN
                    IF EXISTS
                    (
                        SELECT 1
                        FROM dbo.Reservations
                        WHERE PhoneNumberId = @id AND EED IS NULL
                    )
                    BEGIN
                        SET @deleteResult = -1;
                    END
                    ELSE
                    BEGIN
                        DELETE FROM dbo.Reservations WHERE PhoneNumberId = @id;
                        DELETE FROM dbo.PhoneNumbers WHERE Id = @id;
                        SET @deleteResult = 1;
                    END
                END

                COMMIT TRANSACTION;
                SELECT @deleteResult;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;
                THROW;
            END CATCH
            """,
            new SqlParameter("@id", id))
            ?? throw new InvalidOperationException("Phone number deletion returned no result.");

        return Convert.ToInt32(result) switch
        {
            -1 => PhoneNumberDeleteResult.ActiveReservation,
            0 => PhoneNumberDeleteResult.NotFound,
            1 => PhoneNumberDeleteResult.Deleted,
            _ => throw new InvalidOperationException("Phone number deletion returned an invalid result.")
        };
    }
}