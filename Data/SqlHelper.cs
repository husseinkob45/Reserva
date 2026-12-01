    using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class SqlHelper
{
    private static string _connStr = string.Empty;

    public static void Initialize(string connectionString)
    {
        _connStr = connectionString;
    }

    // ---------- Inline SQL methods (existing) ----------

    public static List<T> Query<T>(
        string sql,
        Func<SqlDataReader, T> mapper,
        params SqlParameter[] parameters)
    {
        var results = new List<T>();
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(mapper(reader));
        }
        return results;
    }

    public static int Execute(
        string sql,
        params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(
        string sql,
        params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteScalar();
    }

    // ---------- Stored Procedure methods (new) ----------

    public static List<T> StoredProcedureQuery<T>(
        string spName,
        Func<SqlDataReader, T> mapper,
        params SqlParameter[] parameters)
    {
        var results = new List<T>();
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(spName, conn)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(mapper(reader));
        }
        return results;
    }

    public static int StoredProcedureExecute(
        string spName,
        params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(spName, conn)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteNonQuery();
    }

    public static object? StoredProcedureScalar(
        string spName,
        params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connStr);
        conn.Open();
        using var cmd = new SqlCommand(spName, conn)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };
        if (parameters != null && parameters.Length > 0)
        {
            cmd.Parameters.AddRange(parameters);
        }
        return cmd.ExecuteScalar();
    }
}