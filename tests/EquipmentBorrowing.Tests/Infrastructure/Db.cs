using System.Globalization;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentBorrowing.Tests.Infrastructure;

public sealed record BorrowingRow(
    int Id, string StudentNumber, string EquipmentCode, string Status,
    DateOnly ExpectedReturnDate, DateOnly? ReturnedDate);

/// <summary>
/// Direct PostgreSQL access for fixture reset and independent read-back.
/// Every call opens a NEW, non-pooled physical connection, so assertions never share
/// a connection or EF context with the API under test.
/// </summary>
public sealed class Db
{
    private readonly string _connectionString;
    private readonly string _freshConnectionString;

    public Db(string connectionString)
    {
        _connectionString = connectionString;
        _freshConnectionString = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString;
    }

    public void Migrate()
    {
        var options = new DbContextOptionsBuilder<EquipmentBorrowingDbContext>()
            .UseNpgsql(_connectionString).Options;
        using var context = new EquipmentBorrowingDbContext(options);
        context.Database.Migrate();
    }

    public async Task<NpgsqlConnection> OpenFreshAsync()
    {
        var connection = new NpgsqlConnection(_freshConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = await OpenFreshAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = await OpenFreshAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public Task ClearAllAsync() =>
        ExecuteAsync("""TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;""");

    /// <summary>S1-S4 / E1-E7 fixture, relative to D. Resets everything first.</summary>
    public async Task ResetAndSeedAsync()
    {
        var sql = string.Join("\n",
            """TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;""",
            """
            INSERT INTO "Students" ("StudentNumber","Name","ContactInformation","IsAllowedToBorrow","ActiveBorrowings") VALUES
              ('ST-100','Ada Cruz',NULL,TRUE,1),
              ('ST-200','Ben Diaz',NULL,FALSE,0),
              ('ST-300','Cara Lim',NULL,TRUE,2),
              ('ST-400','Dani Ong',NULL,TRUE,0);
            """,
            """
            INSERT INTO "Equipment" ("EquipmentIdentifier","Name","Description","IsAvailable") VALUES
              ('EQ-001','Camera',NULL,FALSE),
              ('EQ-002','Laptop',NULL,TRUE),
              ('EQ-003','Projector',NULL,TRUE),
              ('EQ-004','Tablet',NULL,FALSE),
              ('EQ-005','Microphone',NULL,FALSE),
              ('EQ-006','Tripod',NULL,TRUE),
              ('EQ-007','Speaker',NULL,TRUE);
            """,
            // Insert order fixes borrowing IDs 1..4 (E1 active, E3 returned, E4 active, E5 active).
            BorrowingInsert("ST-100", "EQ-001", -9, -1, null, "Active"),
            BorrowingInsert("ST-100", "EQ-003", -8, 2, -2, "Returned"),
            BorrowingInsert("ST-300", "EQ-004", -7, 2, null, "Active"),
            BorrowingInsert("ST-300", "EQ-005", -7, 2, null, "Active"));
        await ExecuteAsync(sql);
    }

    // Values below are fixture constants (never user input), so literals are safe and avoid NULL-typing issues.
    private static string DateLit(DateOnly d) =>
        $"DATE '{d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}'";

    private static string TimestampLit(int dayOffset) =>
        "'" + FixedClock.LocalMidnightUtc(TestData.D.AddDays(dayOffset)).UtcDateTime
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "+00'::timestamptz";

    private static string BorrowingInsert(
        string student, string equipment, int borrowedOffset, int expectedOffset, int? returnedOffset, string status)
    {
        var returned = returnedOffset is null ? "NULL" : DateLit(TestData.D.AddDays(returnedOffset.Value));
        return "INSERT INTO \"Borrowings\" (\"StudentId\",\"EquipmentId\",\"BorrowDate\",\"ExpectedReturnDate\",\"ReturnedDate\",\"Status\") "
            + $"SELECT s.\"Id\", e.\"Id\", {TimestampLit(borrowedOffset)}, {DateLit(TestData.D.AddDays(expectedOffset))}, {returned}, '{status}' "
            + $"FROM \"Students\" s, \"Equipment\" e WHERE s.\"StudentNumber\" = '{student}' AND e.\"EquipmentIdentifier\" = '{equipment}';";
    }

    public async Task<List<BorrowingRow>> BorrowingRowsAsync()
    {
        await using var connection = await OpenFreshAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT b."Id", s."StudentNumber", e."EquipmentIdentifier", b."Status", b."ExpectedReturnDate", b."ReturnedDate"
            FROM "Borrowings" b
            JOIN "Students" s ON s."Id" = b."StudentId"
            JOIN "Equipment" e ON e."Id" = b."EquipmentId"
            ORDER BY b."Id"
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<BorrowingRow>();
        while (await reader.ReadAsync())
        {
            rows.Add(new BorrowingRow(
                reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetFieldValue<DateOnly>(4),
                reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5)));
        }
        return rows;
    }

    public Task<bool> EquipmentAvailableAsync(string code) =>
        ScalarAsync<bool>($"""SELECT "IsAvailable" FROM "Equipment" WHERE "EquipmentIdentifier" = '{code}'""");

    public Task<int> StudentActiveCountAsync(string number) =>
        ScalarAsync<int>($"""SELECT "ActiveBorrowings" FROM "Students" WHERE "StudentNumber" = '{number}'""");

    public Task<long> CountAsync(string table) =>
        ScalarAsync<long>($"SELECT COUNT(*) FROM \"{table}\"");

    /// <summary>Full text dump of all three tables, for "no changes" comparisons.</summary>
    public async Task<string> SnapshotAsync()
    {
        var lines = new List<string>();
        lines.AddRange(await DumpAsync("""SELECT "Id","StudentNumber","Name","ContactInformation","IsAllowedToBorrow","ActiveBorrowings" FROM "Students" ORDER BY "Id" """));
        lines.AddRange(await DumpAsync("""SELECT "Id","EquipmentIdentifier","Name","Description","IsAvailable" FROM "Equipment" ORDER BY "Id" """));
        lines.AddRange(await DumpAsync("""SELECT "Id","StudentId","EquipmentId","BorrowDate","ExpectedReturnDate","ReturnedDate","Status" FROM "Borrowings" ORDER BY "Id" """));
        return string.Join("\n", lines);
    }

    private async Task<List<string>> DumpAsync(string sql)
    {
        await using var connection = await OpenFreshAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            var values = new string[reader.FieldCount];
            for (var i = 0; i < values.Length; i++)
                values[i] = reader.IsDBNull(i) ? "<null>" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture) ?? "";
            lines.Add(string.Join("|", values));
        }
        return lines;
    }
}
