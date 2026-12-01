using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ReservationStore
{
    public static List<Reservation> GetAll()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetAllReservations",
            ReservationMapper.Map
        );
    }

    public static Reservation? GetById(int id)
    {
        var results = SqlHelper.StoredProcedureQuery(
            "GetReservationById",
            ReservationMapper.Map,
            new SqlParameter("@id", id)
        );
        return results.FirstOrDefault();
    }

    public static Reservation Add(int clientId, int phoneNumberId, DateTime bed)
    {
        var newId = (int)SqlHelper.StoredProcedureScalar(
            "AddReservation",
            new SqlParameter("@clientId", clientId),
            new SqlParameter("@phoneNumberId", phoneNumberId),
            new SqlParameter("@bed", bed)
        )!;

        return new Reservation
        {
            Id = newId,
            ClientId = clientId,
            PhoneNumberId = phoneNumberId,
            BED = bed,
            EED = null
        };
    }

    public static bool End(int id, DateTime eed)
    {
        var rows = SqlHelper.Execute(
            """
            UPDATE dbo.Reservations
            SET EED = @eed
            WHERE Id = @id AND EED IS NULL
            """,
            new SqlParameter("@id", id),
            new SqlParameter("@eed", eed)
        );
        return rows > 0;
    }
}