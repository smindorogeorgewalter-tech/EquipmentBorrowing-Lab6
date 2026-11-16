using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Domain;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class StudentsViewModel : ViewModelBase
{
    private readonly IStudentRepository _studentRepository;
    private readonly RegisterStudentService _registerStudentService;

    public ObservableCollection<Student> Students { get; } = new();

    [ObservableProperty]
    private Student? selectedStudent;

    [ObservableProperty]
    private string studentNumber = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string contactInformation = string.Empty;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isError;

    [ObservableProperty]
    private bool hasStatusMessage;

    [ObservableProperty]
    private bool isBusy;

    public event Action? StudentRegistered;

    public StudentsViewModel(
        IStudentRepository studentRepository,
        RegisterStudentService registerStudentService)
    {
        _studentRepository = studentRepository;
        _registerStudentService = registerStudentService;
    }

    public async Task LoadAsync()
    {
        var students = await _studentRepository.GetAllAsync();

        Students.Clear();

        foreach (var student in students)
        {
            Students.Add(student);
        }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;

        try
        {
            var result = await _registerStudentService.RegisterAsync(
                StudentNumber,
                Name,
                ContactInformation);

            if (!result.Success)
            {
                SetStatus(result.Message, true);
                return;
            }

            await LoadAsync();

            StudentNumber = string.Empty;
            Name = string.Empty;
            ContactInformation = string.Empty;

            SetStatus(result.Message, false);
            StudentRegistered?.Invoke();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetStatus(string message, bool error)
    {
        StatusMessage = message;
        IsError = error;
        HasStatusMessage = true;
    }
}