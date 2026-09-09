using EquipmentBorrowing.Domain;
using System;

namespace EquipmentBorrowing.Desktop.ViewModels;

/// <summary>
/// Read-only shape of an active Borrowing for display, pre-joined with the
/// student and equipment names so the View doesn't need to look them up.
/// Purely presentational - contains no business logic.
/// </summary>
public class BorrowingRowViewModel
{
    public int Id { get; }
    public string StudentName { get; }
    public string EquipmentName { get; }
    public DateTime BorrowDate { get; }
    public DateTime ExpectedReturnDate { get; }

    public BorrowingRowViewModel(Borrowing borrowing, string studentName, string equipmentName)
    {
        Id = borrowing.Id;
        StudentName = studentName;
        EquipmentName = equipmentName;
        BorrowDate = borrowing.BorrowDate;
        ExpectedReturnDate = borrowing.ExpectedReturnDate;
    }
}
