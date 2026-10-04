using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

/// <summary>One row of the Active Borrowings screen (student + equipment + dates).</summary>
public record ActiveBorrowingRow(
    int BorrowingId, string StudentName, string EquipmentName,
    DateTime BorrowDate, DateTime ExpectedReturnDate);

/// <summary>
/// Read-only LINQ queries used for display and reporting. All use AsNoTracking()
/// because nothing returned here is modified and saved.
/// </summary>
public class BorrowingQueries
{
    private readonly EquipmentBorrowingDbContext _context;

    public BorrowingQueries(EquipmentBorrowingDbContext context) => _context = context;

    // Query 1 - Available equipment (shown when choosing what to borrow)
    public IQueryable<Equipment> AvailableEquipmentQuery() =>
        _context.Equipment
            .AsNoTracking()
            .Where(e => e.IsAvailable)
            .OrderBy(e => e.Name);

    public async Task<IReadOnlyList<Equipment>> GetAvailableEquipmentAsync() =>
        await AvailableEquipmentQuery().ToListAsync();

    // Query 2 - Active borrowings with student and equipment (Active Borrowings screen)
    public IQueryable<ActiveBorrowingRow> ActiveBorrowingsQuery() =>
        from b in _context.Borrowings.AsNoTracking()
        join s in _context.Students on b.StudentId equals s.Id
        join e in _context.Equipment on b.EquipmentId equals e.Id
        where b.Status == BorrowingStatus.Active
        orderby b.BorrowDate
        select new ActiveBorrowingRow(b.Id, s.Name, e.Name, b.BorrowDate, b.ExpectedReturnDate);

    public async Task<IReadOnlyList<ActiveBorrowingRow>> GetActiveBorrowingsAsync() =>
        await ActiveBorrowingsQuery().ToListAsync();

    // Query 3 - Active borrowings per student (enforces the 3-item limit rule)
    public IQueryable<Borrowing> ActiveBorrowingsForStudentQuery(int studentId) =>
        _context.Borrowings
            .AsNoTracking()
            .Where(b => b.StudentId == studentId && b.Status == BorrowingStatus.Active);

    public Task<int> CountActiveBorrowingsForStudentAsync(int studentId) =>
        ActiveBorrowingsForStudentQuery(studentId).CountAsync();
}
