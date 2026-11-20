using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Application.Interfaces;

public sealed record BorrowingDetails(
    int Id,
    int StudentId,
    int EquipmentId,
    DateTime BorrowedDate,
    DateTime ExpectedReturnDate,
    DateTime? ReturnedDate,
    BorrowingStatus Status,
    string StudentNumber,
    string StudentName,
    string EquipmentCode,
    string EquipmentName);

public interface IBorrowingReadRepository
{
    Task<BorrowingDetails?> GetByIdAsync(int id);
    Task<IReadOnlyList<BorrowingDetails>> SearchAsync(
        string? search, BorrowingStatus? status, string sort, bool descending);
    Task<IReadOnlyList<BorrowingDetails>> GetForStudentAsync(int studentId);
    Task<IReadOnlyList<BorrowingDetails>> GetForEquipmentAsync(int equipmentId);
}
