
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class InMemoryEquipmentRepository : IEquipmentRepository
{
    private readonly List<Equipment> _equipment = new()
    {
        new Equipment
        {
            Id = 1,
            EquipmentIdentifier = "EQ-001",
            Name = "Oscilloscope"
        },
        new Equipment
        {
            Id = 2,
            EquipmentIdentifier = "EQ-002",
            Name = "Multimeter"
        }
    };

    public Task<Equipment?> GetByIdAsync(int id) =>
        Task.FromResult(_equipment.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<Equipment>> GetAllAsync() =>
        Task.FromResult((IReadOnlyList<Equipment>)_equipment.ToList());

    public Task<bool> ExistsByEquipmentIdentifierAsync(string equipmentIdentifier, int? exceptId = null)
    {
        var normalizedIdentifier = Equipment.NormalizeIdentifier(equipmentIdentifier);
        return Task.FromResult(_equipment.Any(e => e.EquipmentIdentifier == normalizedIdentifier
            && (exceptId == null || e.Id != exceptId)));
    }

    public Task<Equipment> AddAsync(Equipment equipment)
    {
        if (_equipment.Any(item => item.EquipmentIdentifier == equipment.EquipmentIdentifier))
            throw new System.InvalidOperationException("This equipment code is already registered.");
        var created = new Equipment
        {
            Id = _equipment.Count == 0 ? 1 : _equipment.Max(item => item.Id) + 1,
            EquipmentIdentifier = equipment.EquipmentIdentifier,
            Name = equipment.Name,
            Description = equipment.Description
        };
        _equipment.Add(created);
        return Task.FromResult(created);
    }

    public Task UpdateAsync(Equipment equipment) => Task.CompletedTask;
}
