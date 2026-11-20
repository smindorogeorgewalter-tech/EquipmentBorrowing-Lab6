using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class EfEquipmentRepository : IEquipmentRepository
{
    private readonly EquipmentBorrowingDbContext _context;

    public EfEquipmentRepository(EquipmentBorrowingDbContext context) => _context = context;

    // Tracked: the service changes IsAvailable and saves it.
    public Task<Equipment?> GetByIdAsync(int id) =>
        _context.Equipment.FirstOrDefaultAsync(e => e.Id == id);

    // Display only: no tracking needed.
    public async Task<IReadOnlyList<Equipment>> GetAllAsync() =>
        await _context.Equipment.AsNoTracking().OrderBy(e => e.Id).ToListAsync();

    public Task<bool> ExistsByEquipmentIdentifierAsync(string equipmentIdentifier, int? exceptId = null)
    {
        var normalizedIdentifier = Equipment.NormalizeIdentifier(equipmentIdentifier);
        return _context.Equipment.AnyAsync(
            e => e.EquipmentIdentifier == normalizedIdentifier && (exceptId == null || e.Id != exceptId));
    }

    public async Task<Equipment> AddAsync(Equipment equipment)
    {
        _context.Equipment.Add(equipment);
        await _context.SaveChangesAsync();
        return equipment;
    }

    public async Task UpdateAsync(Equipment equipment)
    {
        if (_context.Entry(equipment).State == EntityState.Detached)
            _context.Equipment.Update(equipment);

        await _context.SaveChangesAsync();
    }
}
