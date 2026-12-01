using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ClientReportMapper
{
    public static ClientReport Map(SqlDataReader reader)
    {
        return new ClientReport
        {
            ClientType = reader["ClientType"].ToString() ?? string.Empty,
            NumberOfClients = (int)reader["NumberOfClients"]
        };
    }
}