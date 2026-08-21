using System;

namespace EquipmentBorrowing.Domain;

public record Borrowing
{
    public int Id { get; init; }
    public int StudentId { get; init; }
    public int EquipmentId { get; init; }
    public DateTime BorrowDate { get; init; }
    public DateTime ExpectedReturnDate { get; init; }
    public BorrowingStatus Status { get; private set; }

    public Borrowing(int studentId, int equipmentId, DateTime borrowDate, DateTime expectedReturnDate)
    {
        StudentId = studentId;
        EquipmentId = equipmentId;
        BorrowDate = borrowDate;
        ExpectedReturnDate = expectedReturnDate;
        Status = BorrowingStatus.Active;
    }

    public void MarkAsReturned() => Status = BorrowingStatus.Returned;
}