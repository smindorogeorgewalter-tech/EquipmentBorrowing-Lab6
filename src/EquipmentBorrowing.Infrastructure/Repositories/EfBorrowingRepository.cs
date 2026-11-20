using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class EfBorrowingRepository : IBorrowingRepository
{
    private readonly EquipmentBorrowingDbContext _context;

    public EfBorrowingRepository(EquipmentBorrowingDbContext context) => _context = context;

    public async Task<Borrowing> AddAsync(Borrowing borrowing)
    {
        _context.Borrowings.Add(borrowing);
        await _context.SaveChangesAsync(); // EF assigns borrowing.Id here
        return borrowing;
    }

    // Display only: no tracking needed.
    public async Task<IReadOnlyList<Borrowing>> GetAllAsync() =>
        await _context.Borrowings.AsNoTracking().OrderBy(b => b.Id).ToListAsync();

    // Tracked: ReturnEquipmentService changes the status and saves it.
    public Task<Borrowing?> GetByIdAsync(int id) =>
        _context.Borrowings.FirstOrDefaultAsync(b => b.Id == id);

    public async Task UpdateAsync(Borrowing borrowing)
    {
        if (_context.Entry(borrowing).State == EntityState.Detached)
            _context.Borrowings.Update(borrowing);

        await _context.SaveChangesAsync();
    }
}
