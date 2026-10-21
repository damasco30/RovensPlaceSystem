using Npgsql;

namespace RovensPlaceSystem.Data;

public static class PostgresConnectionString
{
    public static string Normalize(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return connectionString;

        var uri = new Uri(connectionString);
        var credentials = Uri.UnescapeDataString(uri.UserInfo);
        var separator = credentials.IndexOf(':');
        if (separator < 1 || uri.AbsolutePath.Length < 2)
            throw new InvalidOperationException("DATABASE_URL must include a PostgreSQL username, password, and database name.");

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = credentials[..separator],
            Password = credentials[(separator + 1)..],
            SslMode = SslMode.Require,
            ChannelBinding = ChannelBinding.Require,
            Pooling = true
        };

        return builder.ConnectionString;
    }
}
