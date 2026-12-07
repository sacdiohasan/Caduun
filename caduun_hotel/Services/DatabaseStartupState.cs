using Npgsql;

namespace caduun_hotel.Services;

public class DatabaseStartupState
{
    public bool IsReady { get; set; } = true;
    public string? ErrorMessage { get; set; }
    public string HostInfo { get; set; } = string.Empty;

    public void SetHostFromConnectionString(string connectionString)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            HostInfo = $"Host={builder.Host};Port={builder.Port};Database={builder.Database};Username={builder.Username}";
        }
        catch
        {
            HostInfo = "Invalid connection string format";
        }
    }
}
