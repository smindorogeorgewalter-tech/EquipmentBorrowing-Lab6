using EquipmentBorrowing.Contracts;

namespace EquipmentBorrowing.Desktop.ViewModels;

public sealed class EquipmentRowViewModel(EquipmentDto equipment)
{
    public int Id => equipment.Id;
    public string EquipmentCode => equipment.EquipmentCode;
    public string Name => equipment.Name;
    public string? Description => equipment.Description;
    public bool IsAvailable => equipment.IsAvailable;
    public string StatusText => IsAvailable ? "Available" : "Borrowed";
}
