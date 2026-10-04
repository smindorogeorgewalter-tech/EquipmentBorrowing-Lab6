using Microsoft.EntityFrameworkCore;
using System.Text;

namespace EquipmentBorrowing.Infrastructure.Persistence;

/// <summary>
/// Writes the SQL that EF Core generates for the LINQ queries in
/// BorrowingQueries to a text file, so it can be inspected and documented.
/// </summary>
public static class SqlInspector
{
    public static string OutputFile { get; } =
        Path.Combine(Path.GetDirectoryName(DatabasePaths.DatabaseFile)!, "generated-sql.txt");

    public static void WriteGeneratedSql(EquipmentBorrowingDbContext context)
    {
        var queries = new Repositories.BorrowingQueries(context);
        var sb = new StringBuilder();

        sb.AppendLine("=== Query 1: Available equipment ===");
        sb.AppendLine(queries.AvailableEquipmentQuery().ToQueryString());
        sb.AppendLine();
        sb.AppendLine("=== Query 2: Active borrowings with student and equipment ===");
        sb.AppendLine(queries.ActiveBorrowingsQuery().ToQueryString());
        sb.AppendLine();
        sb.AppendLine("=== Query 3: Active borrowings for student 3 ===");
        sb.AppendLine(queries.ActiveBorrowingsForStudentQuery(3).ToQueryString());

        File.WriteAllText(OutputFile, sb.ToString());
    }
}
