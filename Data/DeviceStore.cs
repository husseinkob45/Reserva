using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class DeviceStore
{
    public static void Initialize(string connectionString)
    {
        SqlHelper.Initialize(connectionString);
    }

    public static List<Device> GetAll()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetAllDevices",
            DeviceMapper.Map
        );
    }

    public static Device? GetById(int id)
    {
        var results = SqlHelper.StoredProcedureQuery(
            "GetDeviceById",
            DeviceMapper.Map,
            new SqlParameter("@id", id)
        );
        return results.FirstOrDefault();
    }

    public static Device Add(string name)
    {
        var newId = (int)SqlHelper.StoredProcedureScalar(
            "AddDevice",
            new SqlParameter("@name", name)
        )!;

        return new Device { Id = newId, Name = name };
    }

    public static bool Update(int id, string newName)
{
    var rows = SqlHelper.Execute(
        "UPDATE Devices SET Name = @name WHERE Id = @id",
        new SqlParameter("@name", newName),
        new SqlParameter("@id", id)
    );
    return rows > 0;
}
    public static bool Delete(int id)
    {
        var rows = SqlHelper.StoredProcedureExecute(
            "DeleteDevice", 
            new SqlParameter("@id", id)
        );
        return rows > 0;
    }
}