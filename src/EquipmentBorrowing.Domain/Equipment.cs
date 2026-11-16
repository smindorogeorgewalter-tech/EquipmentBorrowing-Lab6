
namespace EquipmentBorrowing.Domain;

public class Equipment
{
    private string _equipmentIdentifier = string.Empty;
    private string _name = string.Empty;
    private string? _description;

    public int Id { get; init; }

    public string EquipmentIdentifier
    {
        get => _equipmentIdentifier;
        init => _equipmentIdentifier = NormalizeIdentifier(value);
    }

    public string Name
    {
        get => _name;
        init => _name = NormalizeRequiredText(value, nameof(Name));
    }

    public string? Description
    {
        get => _description;
        init => _description = NormalizeOptionalText(value);
    }

    public bool IsAvailable { get; private set; } = true;

    public void UpdateInformation(
        string equipmentIdentifier,
        string name,
        string? description)
    {
        _equipmentIdentifier = NormalizeIdentifier(equipmentIdentifier);
        _name = NormalizeRequiredText(name, nameof(Name));
        _description = NormalizeOptionalText(description);
    }

    public void MarkAsBorrowed() => IsAvailable = false;

    public void MarkAsReturned() => IsAvailable = true;

    public static string NormalizeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Equipment identifier is required.");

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
