namespace EquipmentBorrowing.Infrastructure.Persistence;

public static class DatabasePaths
{
    public static string DatabaseFile { get; } = BuildPath();

    public static string ConnectionString => $"Data Source={DatabaseFile}";

    private static string BuildPath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EquipmentBorrowing");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "equipmentborrowing.db");
    }
}