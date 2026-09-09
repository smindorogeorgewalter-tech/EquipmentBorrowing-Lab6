using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class InMemoryEquipmentRepository : IEquipmentRepository
{
    // Pre-loading some fake equipment into memory
    private readonly List<Equipment> _equipment = new()
    {
        new Equipment { Id = 1, Name = "Oscilloscope" },
        new Equipment { Id = 2, Name = "Multimeter" }
    };

    public Task<Equipment?> GetByIdAsync(int id) =>
        Task.FromResult(_equipment.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<Equipment>> GetAllAsync() =>
        Task.FromResult((IReadOnlyList<Equipment>)_equipment.ToList());

    public Task UpdateAsync(Equipment equipment) => Task.CompletedTask;
}
