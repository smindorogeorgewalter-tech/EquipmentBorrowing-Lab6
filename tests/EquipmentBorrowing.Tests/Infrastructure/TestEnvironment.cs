using Npgsql;

namespace EquipmentBorrowing.Tests.Infrastructure;

public static class TestEnvironment
{
    public const string VariableName = "EQUIPMENTBORROWING_TEST_DB_CONNECTION";

    /// <summary>
    /// Reads the disposable-database connection string from the environment (never from the repository)
    /// and refuses any database whose name does not look like a test database, to protect real data.
    /// </summary>
    public static string RequireConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable(VariableName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Set {VariableName} to a connection string for a disposable PostgreSQL database " +
                "(its name must contain 'lab6' or 'test'). Do not commit credentials.");

        var database = new NpgsqlConnectionStringBuilder(connectionString).Database ?? string.Empty;
        if (!database.Contains("lab6", StringComparison.OrdinalIgnoreCase)
            && !database.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Refusing to run destructive tests against database '{database}'. " +
                "Use a disposable database whose name contains 'lab6' or 'test'.");

        return connectionString;
    }
}
