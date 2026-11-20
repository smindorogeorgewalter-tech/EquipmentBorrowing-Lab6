using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Desktop.Services;
using System.Collections.ObjectModel;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class StudentsViewModel : ViewModelBase
{
    private readonly EquipmentBorrowingApiClient _api;

    public ObservableCollection<StudentDto> Students { get; } = new();

    [ObservableProperty] private StudentDto? selectedStudent;
    [ObservableProperty] private string studentNumber = string.Empty;
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string contactInformation = string.Empty;
    [ObservableProperty] private string statusMessage = string.Empty;
    [ObservableProperty] private bool isError;
    [ObservableProperty] private bool hasStatusMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading;

    public string FormTitle => SelectedStudent is null ? "Register New Student" : "Edit Student";
    public string SaveButtonText => SelectedStudent is null ? "Register Student" : "Save Changes";
    public bool HasSelectedStudent => SelectedStudent is not null;
    public event Action? StudentChanged;

    public StudentsViewModel(EquipmentBorrowingApiClient api) => _api = api;

    partial void OnSelectedStudentChanged(StudentDto? value)
    {
        StudentNumber = value?.StudentNumber ?? string.Empty;
        Name = value?.FullName ?? string.Empty;
        ContactInformation = value?.Contact ?? string.Empty;
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(HasSelectedStudent));
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var students = await _api.GetStudentsAsync();
            var selectedId = SelectedStudent?.Id;
            Students.Clear();
            foreach (var student in students) Students.Add(student);
            SelectedStudent = selectedId is null ? null : Students.FirstOrDefault(student => student.Id == selectedId);
            if (students.Count == 0 && selectedId is null) ClearForm();
        }
        catch (ApiClientException ex)
        {
            SetStatus(ex.Message, true);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (IsBusy) return;
        if (string.IsNullOrWhiteSpace(StudentNumber) || string.IsNullOrWhiteSpace(Name))
        {
            SetStatus("Student number and full name are required.", true);
            return;
        }

        IsBusy = true;
        try
        {
            var request = new StudentWriteRequest(StudentNumber.Trim(), Name.Trim(), Optional(ContactInformation));
            var selectedId = SelectedStudent?.Id;
            if (selectedId is null)
                await _api.CreateStudentAsync(request);
            else
                await _api.UpdateStudentAsync(selectedId.Value, request);

            await LoadAsync();
            ClearForm();
            SetStatus(selectedId is null ? "Student registered." : "Student details updated.", false);
            StudentChanged?.Invoke();
        }
        catch (ApiClientException ex)
        {
            if (ex.OutcomeMayBeUnknown) await LoadAsync();
            SetStatus(ex.Message, true);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ToggleEligibilityAsync()
    {
        if (IsBusy || SelectedStudent is null) return;
        IsBusy = true;
        try
        {
            var updated = await _api.SetEligibilityAsync(SelectedStudent.Id, !SelectedStudent.IsEligible);
            await LoadAsync();
            SetStatus(updated.IsEligible ? "Borrowing eligibility enabled." : "Borrowing eligibility restricted.", false);
            StudentChanged?.Invoke();
        }
        catch (ApiClientException ex)
        {
            if (ex.OutcomeMayBeUnknown) await LoadAsync();
            SetStatus(ex.Message, true);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void ClearForm()
    {
        SelectedStudent = null;
        StudentNumber = string.Empty;
        Name = string.Empty;
        ContactInformation = string.Empty;
    }

    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void SetStatus(string message, bool error)
    {
        StatusMessage = message;
        IsError = error;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }
}
