
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class InMemoryStudentRepository : IStudentRepository
{
    private readonly List<Student> _students = new()
    {
        new Student
        {
            Id = 1,
            StudentNumber = "STU-001",
            Name = "Alice"
        },
        new Student
        {
            Id = 2,
            StudentNumber = "STU-002",
            Name = "Bob"
        }
    };

    public Task<Student?> GetByIdAsync(int id) =>
        Task.FromResult(_students.FirstOrDefault(s => s.Id == id));

    public Task<IReadOnlyList<Student>> GetAllAsync() =>
        Task.FromResult((IReadOnlyList<Student>)_students.ToList());

    public Task<bool> ExistsByStudentNumberAsync(string studentNumber, int? exceptId = null)
    {
        var normalizedNumber = Student.NormalizeIdentifier(studentNumber);

        return Task.FromResult(_students.Any(
            s => s.StudentNumber == normalizedNumber && (exceptId == null || s.Id != exceptId)));
    }

    public Task<Student> AddAsync(Student student)
    {
        if (_students.Any(s => s.StudentNumber == student.StudentNumber))
            throw new System.InvalidOperationException(
                "This student number is already registered.");

        var nextId = _students.Count == 0
            ? 1
            : _students.Max(s => s.Id) + 1;

        var registeredStudent = new Student
        {
            Id = nextId,
            StudentNumber = student.StudentNumber,
            Name = student.Name,
            ContactInformation = student.ContactInformation
        };

        _students.Add(registeredStudent);

        return Task.FromResult(registeredStudent);
    }

    public Task UpdateAsync(Student student) => Task.CompletedTask;
}
