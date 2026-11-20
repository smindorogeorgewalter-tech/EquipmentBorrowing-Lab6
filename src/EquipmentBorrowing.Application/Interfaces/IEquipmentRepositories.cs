using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Interfaces;

public interface IEquipmentRepository
{
    Task<Equipment?> GetByIdAsync(int id);
    Task<IReadOnlyList<Equipment>> GetAllAsync();
    Task<bool> ExistsByEquipmentIdentifierAsync(string equipmentIdentifier, int? exceptId = null);
    Task<Equipment> AddAsync(Equipment equipment);
    Task UpdateAsync(Equipment equipment);
}
