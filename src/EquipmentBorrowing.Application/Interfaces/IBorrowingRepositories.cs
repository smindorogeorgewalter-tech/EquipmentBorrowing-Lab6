using EquipmentBorrowing.Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Interfaces;

public interface IBorrowingRepository
{
    /// <summary>
    /// Persists a new borrowing and returns the stored instance, which will
    /// have an Id assigned by the repository (Borrowing.Id is not set by
    /// its constructor).
    /// </summary>
    Task<Borrowing> AddAsync(Borrowing borrowing);
    Task<IReadOnlyList<Borrowing>> GetAllAsync();
    Task<Borrowing?> GetByIdAsync(int id);
    Task UpdateAsync(Borrowing borrowing);
}
