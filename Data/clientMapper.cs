using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ClientMapper
{
    public static Client Map(SqlDataReader reader)
    {
        var typeValue = (int)reader["Type"];
        var client = new Client
        {
            Id = (int)reader["Id"],
            Name = reader["Name"].ToString() ?? string.Empty,
            Type = (ClientType)typeValue
        };

        // BirthDate can be NULL in the DB → check before reading
        var birthDateOrdinal = reader.GetOrdinal("BirthDate");
        if (!reader.IsDBNull(birthDateOrdinal))
        {
            client.BirthDate = reader.GetDateTime(birthDateOrdinal);
        }
 
        return client;
    }
}