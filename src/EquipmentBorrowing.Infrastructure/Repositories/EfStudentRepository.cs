
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class EfStudentRepository : IStudentRepository
{
    private readonly EquipmentBorrowingDbContext _context;

    public EfStudentRepository(EquipmentBorrowingDbContext context) =>
        _context = context;

    public Task<Student?> GetByIdAsync(int id) =>
        _context.Students.FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IReadOnlyList<Student>> GetAllAsync() =>
        await _context.Students
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync();

    public Task<bool> ExistsByStudentNumberAsync(string studentNumber, int? exceptId = null)
    {
        var normalizedNumber = Student.NormalizeIdentifier(studentNumber);

        return _context.Students.AnyAsync(
            s => s.StudentNumber == normalizedNumber && (exceptId == null || s.Id != exceptId));
    }

    public async Task<Student> AddAsync(Student student)
    {
        _context.Students.Add(student);
        await _context.SaveChangesAsync();

        return student;
    }

    public async Task UpdateAsync(Student student)
    {
        if (_context.Entry(student).State == EntityState.Detached)
            _context.Students.Update(student);

        await _context.SaveChangesAsync();
    }
}
