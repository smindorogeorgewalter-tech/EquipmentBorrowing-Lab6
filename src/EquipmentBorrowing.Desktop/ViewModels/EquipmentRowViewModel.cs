using EquipmentBorrowing.Domain;

namespace EquipmentBorrowing.Desktop.ViewModels;

/// <summary>
/// Read-only shape of an Equipment item for display in the list. This is
/// NOT where business rules live - it only exposes the fields the View
/// needs and a small derived label for convenience.
/// </summary>
public class EquipmentRowViewModel
{
    public int Id { get; }
    public string Name { get; }
    public bool IsAvailable { get; }
    public string StatusText => IsAvailable ? "Available" : "Borrowed";

    public EquipmentRowViewModel(Equipment equipment)
    {
        Id = equipment.Id;
        Name = equipment.Name;
        IsAvailable = equipment.IsAvailable;
    }
}
