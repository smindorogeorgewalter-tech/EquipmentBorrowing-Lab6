namespace EquipmentBorrowing.Domain;

public class Student
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsAllowedToBorrow { get; private set; } = true;
    public int ActiveBorrowings { get; private set; }
    
    public const int MaxBorrowings = 3;

    public bool CanBorrow() => IsAllowedToBorrow && ActiveBorrowings < MaxBorrowings;
    
    public void RecordBorrowing() => ActiveBorrowings++;
    public void RecordReturn() => ActiveBorrowings--;
}