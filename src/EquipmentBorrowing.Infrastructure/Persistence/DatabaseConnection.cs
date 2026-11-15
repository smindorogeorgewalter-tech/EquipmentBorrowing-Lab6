namespace EquipmentBorrowing.Infrastructure.Persistence;

public static class DatabaseConnection
{
    public static string ConnectionString
    {
        get
        {
            var connectionString =
                Environment.GetEnvironmentVariable(
                    "EQUIPMENTBORROWING_DB_CONNECTION");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "The EQUIPMENTBORROWING_DB_CONNECTION " +
                    "environment variable is not configured.");
            }

            return connectionString;
        }
    }
}