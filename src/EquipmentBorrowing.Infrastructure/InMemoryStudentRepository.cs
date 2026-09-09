using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class InMemoryStudentRepository : IStudentRepository
{
    // Pre-loading some fake students into memory
    private readonly List<Student> _students = new()
    {
        new Student { Id = 1, Name = "Alice" },
        new Student { Id = 2, Name = "Bob" }
    };

    public Task<Student?> GetByIdAsync(int id) =>
        Task.FromResult(_students.FirstOrDefault(s => s.Id == id));

    public Task<IReadOnlyList<Student>> GetAllAsync() =>
        Task.FromResult((IReadOnlyList<Student>)_students.ToList());
}
