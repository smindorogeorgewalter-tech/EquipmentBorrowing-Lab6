using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Desktop.ViewModels;

public sealed class BorrowingRowViewModel(BorrowingDto borrowing)
{
    public int Id => borrowing.Id;
    public int StudentId => borrowing.StudentId;
    public int EquipmentId => borrowing.EquipmentId;
    public string StudentName => borrowing.StudentName ?? borrowing.StudentNumber ?? $"Student #{borrowing.StudentId}";
    public string EquipmentName => borrowing.EquipmentName ?? borrowing.EquipmentCode ?? $"Equipment #{borrowing.EquipmentId}";
    public DateOnly BorrowedDate => borrowing.BorrowedDate;
    public DateOnly ExpectedReturnDate => borrowing.ExpectedReturnDate;
    public DateOnly? ReturnedDate => borrowing.ReturnedDate;
    public string Status => borrowing.Status;
    public bool IsActive => borrowing.Status == "Active";
}
