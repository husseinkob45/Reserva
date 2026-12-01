using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ReservationMapper
{
    public static Reservation Map(SqlDataReader reader)
    {
        var reservation = new Reservation
        {
            Id = (int)reader["Id"],
            ClientId = (int)reader["ClientId"],
            PhoneNumberId = (int)reader["PhoneNumberId"],
            BED = reader.GetDateTime(reader.GetOrdinal("BED"))
        };

        // EED is nullable — check before reading
        var eedOrdinal = reader.GetOrdinal("EED");
        if (!reader.IsDBNull(eedOrdinal))
        {
            reservation.EED = reader.GetDateTime(eedOrdinal);
        }

        return reservation;
    }
}