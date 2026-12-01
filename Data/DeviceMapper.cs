using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class DeviceMapper
{
    // Maps a SqlDataReader row to a Device object.
    // This is what gets passed as a Func<SqlDataReader, Device>.
    public static Device Map(SqlDataReader reader)
    {
        return new Device
        {
            Id = (int)reader["Id"],
            Name = reader["Name"].ToString() ?? string.Empty
        };
    }
}