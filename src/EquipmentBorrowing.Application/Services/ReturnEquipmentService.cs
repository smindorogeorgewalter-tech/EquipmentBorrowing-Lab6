using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Domain;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Application.Services;

public enum ReturnFailureReason
{
    None,
    BorrowingNotFound,
    AlreadyReturned,
    EquipmentNotFound
}

/// <summary>
/// Outcome of a return attempt, with a specific reason and user-facing
/// message for the presentation layer to display.
/// </summary>
public class ReturnResult
{
    public bool Success { get; init; }
    public ReturnFailureReason Reason { get; init; } = ReturnFailureReason.None;
    public string Message { get; init; } = string.Empty;

    public static ReturnResult Ok() => new()
    {
        Success = true,
        Message = "Equipment returned successfully."
    };

    public static ReturnResult Fail(ReturnFailureReason reason, string message) => new()
    {
        Success = false,
        Reason = reason,
        Message = message
    };
}

/// <summary>
/// Implements the Return Equipment use case (Laboratory Activity 2, Part F).
/// The business operation lives entirely here: locating the borrowing,
/// validating it can be returned, and updating domain state through the
/// repositories. The Desktop UI only ever calls ReturnAsync.
/// </summary>
public class ReturnEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly TimeProvider _timeProvider;

    public ReturnEquipmentService(
        IBorrowingRepository borrowingRepository,
        IEquipmentRepository equipmentRepository,
        IStudentRepository studentRepository,
        TimeProvider timeProvider)
    {
        _borrowingRepository = borrowingRepository;
        _equipmentRepository = equipmentRepository;
        _studentRepository = studentRepository;
        _timeProvider = timeProvider;
    }

    public async Task<ReturnResult> ReturnAsync(int borrowingId)
    {
        // 1. Locate the active borrowing
        var borrowing = await _borrowingRepository.GetByIdAsync(borrowingId);
        if (borrowing is null)
            return ReturnResult.Fail(ReturnFailureReason.BorrowingNotFound,
                "The selected borrowing record could not be found.");

        // 2. Determine whether it can be returned
        if (borrowing.Status == BorrowingStatus.Returned)
            return ReturnResult.Fail(ReturnFailureReason.AlreadyReturned,
                "This borrowing has already been returned.");

        var equipment = await _equipmentRepository.GetByIdAsync(borrowing.EquipmentId);
        if (equipment is null)
            return ReturnResult.Fail(ReturnFailureReason.EquipmentNotFound,
                "The equipment associated with this borrowing could not be found.");

        var student = await _studentRepository.GetByIdAsync(borrowing.StudentId);

        // 3. Update borrowing status
        borrowing.MarkAsReturned(_timeProvider.GetLocalNow().DateTime);

        // 4. Make the equipment available again
        equipment.MarkAsReturned();

        // Student may no longer exist in edge cases; returning equipment
        // should still succeed even if we can't decrement their count.
        if (student is not null)
        {
            student.RecordReturn();
            await _studentRepository.UpdateAsync(student);
        }

        // 5. Persist changes
        await _borrowingRepository.UpdateAsync(borrowing);
        await _equipmentRepository.UpdateAsync(equipment);

        return ReturnResult.Ok();
    }
}
