using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Services;

public enum BorrowFailureReason
{
    None,
    StudentNotFound,
    EquipmentNotFound,
    StudentNotAllowedToBorrow,
    EquipmentUnavailable
}

/// <summary>
/// Outcome of a borrow attempt. Carries a specific failure reason and a
/// user-facing message so callers (e.g. a ViewModel) can give understandable
/// feedback without re-implementing the business rules themselves.
/// </summary>
public class BorrowResult
{
    public bool Success { get; init; }
    public BorrowFailureReason Reason { get; init; } = BorrowFailureReason.None;
    public string Message { get; init; } = string.Empty;
    public Borrowing? Borrowing { get; init; }

    public static BorrowResult Ok(Borrowing borrowing) => new()
    {
        Success = true,
        Message = "Equipment borrowed successfully.",
        Borrowing = borrowing
    };

    public static BorrowResult Fail(BorrowFailureReason reason, string message) => new()
    {
        Success = false,
        Reason = reason,
        Message = message
    };
}

public class BorrowEquipmentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly TimeProvider _timeProvider;

    // Part F: Receive dependencies through the constructor
    public BorrowEquipmentService(
        IStudentRepository studentRepository,
        IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository,
        TimeProvider timeProvider)
    {
        _studentRepository = studentRepository;
        _equipmentRepository = equipmentRepository;
        _borrowingRepository = borrowingRepository;
        _timeProvider = timeProvider;
    }

    public async Task<BorrowResult> BorrowAsync(int studentId, int equipmentId, DateTime expectedReturnDate)
    {
        // 1. Retrieve data
        var student = await _studentRepository.GetByIdAsync(studentId);
        if (student is null)
            return BorrowResult.Fail(BorrowFailureReason.StudentNotFound, "The selected student could not be found.");

        var equipment = await _equipmentRepository.GetByIdAsync(equipmentId);
        if (equipment is null)
            return BorrowResult.Fail(BorrowFailureReason.EquipmentNotFound, "The selected equipment could not be found.");

        // 2. Business rules
        if (!student.CanBorrow())
            return BorrowResult.Fail(BorrowFailureReason.StudentNotAllowedToBorrow,
                $"{student.Name} is not allowed to borrow more equipment right now (limit: {Student.MaxBorrowings}).");

        if (!equipment.IsAvailable)
            return BorrowResult.Fail(BorrowFailureReason.EquipmentUnavailable,
                $"{equipment.Name} is currently unavailable.");

        // 3. Update domain states
        equipment.MarkAsBorrowed();
        student.RecordBorrowing();

        // 4. Create borrowing record
        var borrowing = new Borrowing(
            student.Id,
            equipment.Id,
            _timeProvider.GetUtcNow().UtcDateTime,
            expectedReturnDate);

        // 5. Save changes via repositories
        await _equipmentRepository.UpdateAsync(equipment);
        var persisted = await _borrowingRepository.AddAsync(borrowing);

        return BorrowResult.Ok(persisted);
    }
}
