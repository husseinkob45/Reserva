using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class PhoneNumberMapper
{
    public static PhoneNumber Map(SqlDataReader reader)
    {
        return new PhoneNumber
        {
            Id = (int)reader["Id"],
            Number = reader["Number"].ToString() ?? string.Empty,
            DeviceId = (int)reader["DeviceId"]
        };
    }
}