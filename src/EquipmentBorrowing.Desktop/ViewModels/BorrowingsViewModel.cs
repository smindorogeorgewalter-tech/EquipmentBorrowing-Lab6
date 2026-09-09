using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Domain;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class BorrowingsViewModel : ViewModelBase
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ReturnEquipmentService _returnEquipmentService;

    /// <summary>Raised after a return succeeds, so other sections
    /// (Equipment) can refresh themselves.</summary>
    public event Action? EquipmentReturned;

    public ObservableCollection<BorrowingRowViewModel> ActiveBorrowings { get; } = new();

    [ObservableProperty]
    private BorrowingRowViewModel? selectedBorrowing;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isError;

    [ObservableProperty]
    private bool hasStatusMessage;

    public BorrowingsViewModel(
        IBorrowingRepository borrowingRepository,
        IEquipmentRepository equipmentRepository,
        IStudentRepository studentRepository,
        ReturnEquipmentService returnEquipmentService)
    {
        _borrowingRepository = borrowingRepository;
        _equipmentRepository = equipmentRepository;
        _studentRepository = studentRepository;
        _returnEquipmentService = returnEquipmentService;
    }

    public async Task LoadAsync()
    {
        var borrowings = await _borrowingRepository.GetAllAsync();
        var equipment = await _equipmentRepository.GetAllAsync();
        var students = await _studentRepository.GetAllAsync();

        ActiveBorrowings.Clear();
        SelectedBorrowing = null;

        foreach (var borrowing in borrowings.Where(b => b.Status == BorrowingStatus.Active))
        {
            var equipmentName = equipment.FirstOrDefault(e => e.Id == borrowing.EquipmentId)?.Name ?? "Unknown equipment";
            var studentName = students.FirstOrDefault(s => s.Id == borrowing.StudentId)?.Name ?? "Unknown student";

            ActiveBorrowings.Add(new BorrowingRowViewModel(borrowing, studentName, equipmentName));
        }
    }

    [RelayCommand]
    private async Task ReturnAsync()
    {
        // --- Presentation validation ---
        if (SelectedBorrowing is null)
        {
            SetStatus("Please select a borrowing to return.", isError: true);
            return;
        }

        // --- Business validation and the actual return operation happen
        //     entirely inside ReturnEquipmentService. ---
        var result = await _returnEquipmentService.ReturnAsync(SelectedBorrowing.Id);

        SetStatus(result.Message, isError: !result.Success);

        if (result.Success)
        {
            await LoadAsync();
            EquipmentReturned?.Invoke();
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsError = isError;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }
}
