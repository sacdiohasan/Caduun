using Npgsql;

namespace caduun_hotel.Data;

public static class ConnectionStringHelper
{
    public static string ResolvePostgresConnectionString(IConfiguration configuration)
    {
        var raw = Environment.GetEnvironmentVariable("DATABASE_URL")
                  ?? configuration.GetConnectionString("DefaultConnection")
                  ?? throw new InvalidOperationException(
                      "PostgreSQL connection string is not configured. Set ConnectionStrings:DefaultConnection or DATABASE_URL.");

        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return ConvertUriToNpgsqlConnectionString(raw);
        }

        return raw;
    }

    private static string ConvertUriToNpgsqlConnectionString(string uriString)
    {
        var uri = new Uri(uriString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = database,
            Username = username,
            Password = password,
            SslMode = SslMode.Require,
            Pooling = true
        };

        return builder.ConnectionString;
    }
}
