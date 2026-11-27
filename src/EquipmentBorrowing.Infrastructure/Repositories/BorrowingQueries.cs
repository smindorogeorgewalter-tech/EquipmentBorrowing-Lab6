using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Application.Interfaces;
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
public class BorrowingQueries : IBorrowingReadRepository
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

    public async Task<BorrowingDetails?> GetByIdAsync(int id) =>
        await (from borrowing in _context.Borrowings.AsNoTracking()
               join student in _context.Students.AsNoTracking() on borrowing.StudentId equals student.Id
               join equipment in _context.Equipment.AsNoTracking() on borrowing.EquipmentId equals equipment.Id
               where borrowing.Id == id
               select new BorrowingDetails(
                   borrowing.Id,
                   borrowing.StudentId,
                   borrowing.EquipmentId,
                   borrowing.BorrowDate,
                   borrowing.ExpectedReturnDate,
                   borrowing.ReturnedDate,
                   borrowing.Status,
                   student.StudentNumber,
                   student.Name,
                   equipment.EquipmentIdentifier,
                   equipment.Name)).SingleOrDefaultAsync();

    public async Task<IReadOnlyList<BorrowingDetails>> SearchAsync(
        string? search, BorrowingStatus? status, string sort, bool descending)
    {
        var query =
            from borrowing in _context.Borrowings.AsNoTracking()
            join student in _context.Students.AsNoTracking() on borrowing.StudentId equals student.Id
            join equipment in _context.Equipment.AsNoTracking() on borrowing.EquipmentId equals equipment.Id
            select new { borrowing, student, equipment };

        if (status is not null)
            query = query.Where(row => row.borrowing.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(row => row.student.Name.ToLower().Contains(term)
                || row.student.StudentNumber.ToLower().Contains(term)
                || row.equipment.Name.ToLower().Contains(term));
        }

        var ordered = sort == "expectedReturnDate"
            ? descending
                ? query.OrderByDescending(row => row.borrowing.ExpectedReturnDate).ThenBy(row => row.borrowing.Id)
                : query.OrderBy(row => row.borrowing.ExpectedReturnDate).ThenBy(row => row.borrowing.Id)
            : descending
                ? query.OrderByDescending(row => row.borrowing.BorrowDate).ThenBy(row => row.borrowing.Id)
                : query.OrderBy(row => row.borrowing.BorrowDate).ThenBy(row => row.borrowing.Id);

        return await ordered.Select(row => new BorrowingDetails(
            row.borrowing.Id,
            row.borrowing.StudentId,
            row.borrowing.EquipmentId,
            row.borrowing.BorrowDate,
            row.borrowing.ExpectedReturnDate,
            row.borrowing.ReturnedDate,
            row.borrowing.Status,
            row.student.StudentNumber,
            row.student.Name,
            row.equipment.EquipmentIdentifier,
            row.equipment.Name)).ToListAsync();
    }

    public async Task<IReadOnlyList<BorrowingDetails>> GetForStudentAsync(int studentId) =>
        await (from borrowing in _context.Borrowings.AsNoTracking()
               join student in _context.Students.AsNoTracking() on borrowing.StudentId equals student.Id
               join equipment in _context.Equipment.AsNoTracking() on borrowing.EquipmentId equals equipment.Id
               where borrowing.StudentId == studentId
               orderby borrowing.BorrowDate, borrowing.Id
               select new BorrowingDetails(
                   borrowing.Id,
                   borrowing.StudentId,
                   borrowing.EquipmentId,
                   borrowing.BorrowDate,
                   borrowing.ExpectedReturnDate,
                   borrowing.ReturnedDate,
                   borrowing.Status,
                   student.StudentNumber,
                   student.Name,
                   equipment.EquipmentIdentifier,
                   equipment.Name)).ToListAsync();

    public async Task<IReadOnlyList<BorrowingDetails>> GetForEquipmentAsync(int equipmentId) =>
        await (from borrowing in _context.Borrowings.AsNoTracking()
               join student in _context.Students.AsNoTracking() on borrowing.StudentId equals student.Id
               join equipment in _context.Equipment.AsNoTracking() on borrowing.EquipmentId equals equipment.Id
               where borrowing.EquipmentId == equipmentId
               orderby borrowing.BorrowDate, borrowing.Id
               select new BorrowingDetails(
                   borrowing.Id,
                   borrowing.StudentId,
                   borrowing.EquipmentId,
                   borrowing.BorrowDate,
                   borrowing.ExpectedReturnDate,
                   borrowing.ReturnedDate,
                   borrowing.Status,
                   student.StudentNumber,
                   student.Name,
                   equipment.EquipmentIdentifier,
                   equipment.Name)).ToListAsync();

    private IQueryable<BorrowingDetails> DetailedBorrowingsQuery() =>
        from borrowing in _context.Borrowings.AsNoTracking()
        join student in _context.Students.AsNoTracking() on borrowing.StudentId equals student.Id
        join equipment in _context.Equipment.AsNoTracking() on borrowing.EquipmentId equals equipment.Id
        select new BorrowingDetails(
            borrowing.Id,
            borrowing.StudentId,
            borrowing.EquipmentId,
            borrowing.BorrowDate,
            borrowing.ExpectedReturnDate,
            borrowing.ReturnedDate,
            borrowing.Status,
            student.StudentNumber,
            student.Name,
            equipment.EquipmentIdentifier,
            equipment.Name);
}
