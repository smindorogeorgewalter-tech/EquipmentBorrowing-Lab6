using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Persistence;

/// <summary>
/// Acquires PostgreSQL row locks before a borrowing transaction reads business state.
/// Requests lock student, equipment (in ascending ID order), then borrowing rows.
/// </summary>
public sealed class BorrowingRowLocker
{
    private readonly EquipmentBorrowingDbContext _context;

    public BorrowingRowLocker(EquipmentBorrowingDbContext context) => _context = context;

    public async Task LockStudentAsync(int id, CancellationToken cancellationToken = default) =>
        _ = await _context.Students
            .FromSqlInterpolated($"SELECT * FROM \"Students\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task LockEquipmentAsync(int id, CancellationToken cancellationToken = default) =>
        _ = await _context.Equipment
            .FromSqlInterpolated($"SELECT * FROM \"Equipment\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task LockBorrowingAsync(int id, CancellationToken cancellationToken = default) =>
        _ = await _context.Borrowings
            .FromSqlInterpolated($"SELECT * FROM \"Borrowings\" WHERE \"Id\" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
