using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class ClientStore
{
    public static List<Client> GetAll()
    {
        return SqlHelper.StoredProcedureQuery(
            "GetAllClients",
            ClientMapper.Map
        );
    }

    public static Client? GetById(int id)
    {
        var results = SqlHelper.StoredProcedureQuery(
            "GetClientById",
            ClientMapper.Map,
            new SqlParameter("@id", id)
        );
        return results.FirstOrDefault();
    }

    public static Client Add(string name, ClientType type, DateTime? birthDate)
    {
        var newId = (int)SqlHelper.StoredProcedureScalar(
            "AddClient",
            new SqlParameter("@name", name),
            new SqlParameter("@type", (int)type),
            new SqlParameter("@birthDate", (object?)birthDate ?? DBNull.Value)
        )!;

        return new Client
        {
            Id = newId,
            Name = name,
            Type = type,
            BirthDate = birthDate
        };
    }

    public static bool Update(int id, string name, ClientType type, DateTime? birthDate)
    {
        var rows = SqlHelper.StoredProcedureExecute(
            "UpdateClient",
            new SqlParameter("@id", id),
            new SqlParameter("@name", name),
            new SqlParameter("@type", (int)type),
            new SqlParameter("@birthDate", (object?)birthDate ?? DBNull.Value)
        );
        return rows > 0;
    }
        public static bool Delete(int id)
    {
        var rows = SqlHelper.StoredProcedureExecute(
            "DeleteClient", 
            new SqlParameter("@id", id)
        );
        return rows > 0;
    }
}