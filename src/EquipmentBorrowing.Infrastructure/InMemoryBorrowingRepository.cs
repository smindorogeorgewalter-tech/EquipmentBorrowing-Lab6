using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Infrastructure.Repositories;

public class InMemoryBorrowingRepository : IBorrowingRepository
{
    private readonly List<Borrowing> _borrowings = new();
    private int _nextId = 1;

    public Task<Borrowing> AddAsync(Borrowing borrowing)
    {
        // Borrowing.Id is init-only and never set by its constructor, so the
        // repository is responsible for assigning identity on persistence.
        var persisted = borrowing with { Id = _nextId++ };
        _borrowings.Add(persisted);
        return Task.FromResult(persisted);
    }

    public Task<IReadOnlyList<Borrowing>> GetAllAsync() =>
        Task.FromResult((IReadOnlyList<Borrowing>)_borrowings.ToList());

    public Task<Borrowing?> GetByIdAsync(int id) =>
        Task.FromResult(_borrowings.FirstOrDefault(b => b.Id == id));

    public Task UpdateAsync(Borrowing borrowing)
    {
        var index = _borrowings.FindIndex(b => b.Id == borrowing.Id);
        if (index >= 0)
        {
            _borrowings[index] = borrowing;
        }

        return Task.CompletedTask;
    }
}
