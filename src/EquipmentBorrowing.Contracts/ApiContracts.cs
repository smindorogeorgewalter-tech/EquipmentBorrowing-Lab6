namespace EquipmentBorrowing.Contracts;

public sealed record ApiError(string Code, string Message);

public sealed record StudentDto(
    int Id,
    string StudentNumber,
    string FullName,
    string? Contact,
    bool IsEligible);

public sealed record StudentWriteRequest(
    string? StudentNumber,
    string? FullName,
    string? Contact);

public sealed record StudentEligibilityRequest(bool? IsEligible);

public sealed record EquipmentDto(
    int Id,
    string EquipmentCode,
    string Name,
    string? Description,
    bool IsAvailable);

public sealed record EquipmentWriteRequest(
    string? EquipmentCode,
    string? Name,
    string? Description);

public sealed record BorrowingDto(
    int Id,
    int StudentId,
    int EquipmentId,
    DateOnly BorrowedDate,
    DateOnly ExpectedReturnDate,
    DateOnly? ReturnedDate,
    string Status,
    string? StudentNumber = null,
    string? StudentName = null,
    string? EquipmentCode = null,
    string? EquipmentName = null);

public sealed record CreateBorrowingRequest(
    int? StudentId,
    int? EquipmentId,
    DateOnly? ExpectedReturnDate);

public sealed record CheckoutRequest(
    int? StudentId,
    IReadOnlyList<int>? EquipmentIds,
    DateOnly? ExpectedReturnDate);

public sealed record CheckoutResponse(IReadOnlyList<BorrowingDto> Borrowings);

public sealed record ReturnBorrowingRequest;
