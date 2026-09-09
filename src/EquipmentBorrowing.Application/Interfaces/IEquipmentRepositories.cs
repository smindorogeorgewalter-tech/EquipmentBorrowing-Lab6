using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Interfaces;

public interface IEquipmentRepository
{
    Task<Equipment?> GetByIdAsync(int id);
    Task<IReadOnlyList<Equipment>> GetAllAsync();
    Task UpdateAsync(Equipment equipment);
}