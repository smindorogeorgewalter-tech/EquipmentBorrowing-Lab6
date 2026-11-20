
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Interfaces;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int id);
    Task<IReadOnlyList<Student>> GetAllAsync();
    Task<bool> ExistsByStudentNumberAsync(string studentNumber, int? exceptId = null);
    Task<Student> AddAsync(Student student);
    Task UpdateAsync(Student student);
}
