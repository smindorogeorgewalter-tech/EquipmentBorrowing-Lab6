
namespace EquipmentBorrowing.Domain;

public class Student
{
    private string _studentNumber = string.Empty;
    private string _name = string.Empty;
    private string? _contactInformation;

    public int Id { get; init; }

    public string StudentNumber
    {
        get => _studentNumber;
        init => _studentNumber = NormalizeIdentifier(value);
    }

    public string Name
    {
        get => _name;
        init => _name = NormalizeRequiredText(value, nameof(Name));
    }

    public string? ContactInformation
    {
        get => _contactInformation;
        init => _contactInformation = NormalizeOptionalText(value);
    }

    public bool IsAllowedToBorrow { get; private set; } = true;

    public int ActiveBorrowings { get; private set; }

    public const int MaxBorrowings = 3;

    public bool CanBorrow() =>
        IsAllowedToBorrow && ActiveBorrowings < MaxBorrowings;

    public void UpdateInformation(
        string studentNumber,
        string name,
        string? contactInformation)
    {
        _studentNumber = NormalizeIdentifier(studentNumber);
        _name = NormalizeRequiredText(name, nameof(Name));
        _contactInformation = NormalizeOptionalText(contactInformation);
    }

    public void SetBorrowingEligibility(bool allowed)
    {
        IsAllowedToBorrow = allowed;
    }

    public void RecordBorrowing() => ActiveBorrowings++;

    public void RecordReturn() => ActiveBorrowings--;

    public static string NormalizeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Student number is required.");

        return value.Trim().ToUpperInvariant();
    }

    private static string NormalizeRequiredText(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{fieldName} is required.");

        return value.Trim();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
