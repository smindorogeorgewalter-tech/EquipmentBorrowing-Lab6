
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Interfaces;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int id);
    Task<IReadOnlyList<Student>> GetAllAsync();
    Task<bool> ExistsByStudentNumberAsync(string studentNumber);
    Task<Student> AddAsync(Student student);
}
