using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class DeviceReportMapper
{
    public static DeviceReport Map(SqlDataReader reader)
    {
        return new DeviceReport
        {
            Device = reader["Device"].ToString() ?? string.Empty,
            PhoneNumbersStatus = reader["PhoneNumbersStatus"].ToString() ?? string.Empty,
            NumberOfPhoneNumbers = (int)reader["NumberOfPhoneNumbers"]
        };
    }
}