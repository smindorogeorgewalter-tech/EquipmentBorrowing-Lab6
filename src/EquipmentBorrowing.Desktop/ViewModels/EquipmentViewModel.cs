using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Domain;
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class EquipmentViewModel : ViewModelBase
{
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly BorrowEquipmentService _borrowEquipmentService;
    private readonly SemaphoreSlim _loadLock = new(1, 1);

    /// <summary>Raised after a borrow succeeds, so other sections (Active
    /// Borrowings) can refresh themselves.</summary>
    public event Action? EquipmentBorrowed;

    public ObservableCollection<EquipmentRowViewModel> Equipment { get; } = new();
    public ObservableCollection<Student> Students { get; } = new();

    [ObservableProperty]
    private EquipmentRowViewModel? selectedEquipment;

    [ObservableProperty]
    private Student? selectedStudent;

    [ObservableProperty]
    private DateTimeOffset? expectedReturnDate = DateTimeOffset.Now.AddDays(7);

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isError;

    [ObservableProperty]
    private bool hasStatusMessage;

    public EquipmentViewModel(
        IEquipmentRepository equipmentRepository,
        IStudentRepository studentRepository,
        BorrowEquipmentService borrowEquipmentService)
    {
        _equipmentRepository = equipmentRepository;
        _studentRepository = studentRepository;
        _borrowEquipmentService = borrowEquipmentService;
    }

    public async Task LoadAsync()
    {
        await _loadLock.WaitAsync();
        try
        {
            var equipment = await _equipmentRepository.GetAllAsync();
            var previouslySelectedEquipmentId = SelectedEquipment?.Id;

            Equipment.Clear();
            foreach (var item in equipment)
            {
                Equipment.Add(new EquipmentRowViewModel(item));
            }

            if (previouslySelectedEquipmentId is not null)
            {
                foreach (var row in Equipment)
                {
                    if (row.Id == previouslySelectedEquipmentId)
                    {
                        SelectedEquipment = row;
                        break;
                    }
                }
            }

            var students = await _studentRepository.GetAllAsync();
            var previouslySelectedStudentId = SelectedStudent?.Id;

            Students.Clear();
            foreach (var student in students)
            {
                Students.Add(student);
            }

            if (previouslySelectedStudentId is not null)
            {
                foreach (var student in Students)
                {
                    if (student.Id == previouslySelectedStudentId)
                    {
                        SelectedStudent = student;
                        break;
                    }
                }
            }
        }
        finally
        {
            _loadLock.Release();
        }
    }

    [RelayCommand]
    private async Task BorrowAsync()
    {
        // --- Presentation validation: required selections and basic input
        //     sanity. No borrowing rules are evaluated here. ---
        if (SelectedStudent is null)
        {
            SetStatus("Please select a student.", isError: true);
            return;
        }

        if (SelectedEquipment is null)
        {
            SetStatus("Please select a piece of equipment.", isError: true);
            return;
        }

        if (ExpectedReturnDate is null)
        {
            SetStatus("Please choose an expected return date.", isError: true);
            return;
        }

        if (ExpectedReturnDate.Value.Date < DateTime.Today)
        {
            SetStatus("Expected return date cannot be in the past.", isError: true);
            return;
        }

        // --- Business validation happens entirely inside the application
        //     service; the ViewModel just reports whatever it decides. ---
        var result = await _borrowEquipmentService.BorrowAsync(
            SelectedStudent.Id,
            SelectedEquipment.Id,
            ExpectedReturnDate.Value.DateTime);

        SetStatus(result.Message, isError: !result.Success);

        if (result.Success)
        {
            await LoadAsync();
            EquipmentBorrowed?.Invoke();
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsError = isError;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }
}