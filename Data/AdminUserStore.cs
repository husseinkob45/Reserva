using DevicesApp.Models;
using Microsoft.Data.SqlClient;

namespace DevicesApp.Data;

public static class AdminUserStore
{
    public static void EnsureSchema()
    {
        SqlHelper.Execute(
            """
            IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Users
                (
                    Id INT IDENTITY(1,1) NOT NULL
                        CONSTRAINT PK_Users PRIMARY KEY,
                    Username NVARCHAR(128) NOT NULL
                        CONSTRAINT UQ_Users_Username UNIQUE,
                    PasswordHash NVARCHAR(64) NOT NULL
                );
            END
            """);
    }

    public static AdminUser? FindByUsername(string username)
    {
        return SqlHelper.Query(
            """
            SELECT Username, PasswordHash
            FROM dbo.Users
            WHERE Username = @username
            """,
            Map,
            new SqlParameter("@username", username))
            .FirstOrDefault();
    }

    public static bool UpdatePassword(string username, string newHash)
    {
        var rows = SqlHelper.Execute(
            """
            UPDATE dbo.Users
            SET PasswordHash = @hash
            WHERE Username = @username
            """,
            new SqlParameter("@hash", newHash),
            new SqlParameter("@username", username));

        return rows > 0;
    }

    private static AdminUser Map(SqlDataReader reader)
    {
        return new AdminUser
        {
            Username = reader.GetString(reader.GetOrdinal("Username")),
            PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash"))
        };
    }
}
