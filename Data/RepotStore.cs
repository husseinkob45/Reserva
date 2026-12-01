using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ReportStore
{
    public static List<ClientReport> GetClientsReport()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetClientsReport",
            ClientReportMapper.Map
        );
    }
        public static List<DeviceReport> GetDevicesReport()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetDevicesReport",
            DeviceReportMapper.Map
        );
    }

    public static DashboardSummary GetDashboardSummary()
    {
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM dbo.Devices) AS TotalDevices,
                (SELECT COUNT(*) FROM dbo.Clients) AS TotalClients,
                (SELECT COUNT(*) FROM dbo.Reservations WHERE EED IS NULL) AS ActiveReservations
            """;

        return SqlHelper.Query(
            sql,
            reader => new DashboardSummary
            {
                TotalDevices = reader.GetInt32(reader.GetOrdinal("TotalDevices")),
                TotalClients = reader.GetInt32(reader.GetOrdinal("TotalClients")),
                ActiveReservations = reader.GetInt32(reader.GetOrdinal("ActiveReservations"))
            }
        ).Single();
    }
}