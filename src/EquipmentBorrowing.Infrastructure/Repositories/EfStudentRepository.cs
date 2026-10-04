using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class EfStudentRepository : IStudentRepository
{
    private readonly EquipmentBorrowingDbContext _context;

    public EfStudentRepository(EquipmentBorrowingDbContext context) => _context = context;

    // Tracked: the service changes ActiveBorrowings. The change is saved by the
    // next SaveChangesAsync on the same DbContext (see the equipment/borrowing repos).
    public Task<Student?> GetByIdAsync(int id) =>
        _context.Students.FirstOrDefaultAsync(s => s.Id == id);

    // Display only: no tracking needed.
    public async Task<IReadOnlyList<Student>> GetAllAsync() =>
        await _context.Students.AsNoTracking().OrderBy(s => s.Id).ToListAsync();
}