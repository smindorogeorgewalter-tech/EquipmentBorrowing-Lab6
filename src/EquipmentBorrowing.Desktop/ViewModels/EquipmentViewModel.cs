using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Desktop.Services;
using System.Collections.ObjectModel;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class EquipmentViewModel : ViewModelBase
{
    private readonly EquipmentBorrowingApiClient _api;

    public event Action? EquipmentBorrowed;
    public event Action? EquipmentChanged;
    public ObservableCollection<EquipmentRowViewModel> Equipment { get; } = new();
    public ObservableCollection<StudentDto> Students { get; } = new();

    [ObservableProperty] private EquipmentRowViewModel? selectedEquipment;
    [ObservableProperty] private StudentDto? selectedStudent;
    [ObservableProperty] private DateTimeOffset? expectedReturnDate = DateTimeOffset.Now.AddDays(7);
    [ObservableProperty] private string equipmentCode = string.Empty;
    [ObservableProperty] private string equipmentName = string.Empty;
    [ObservableProperty] private string equipmentDescription = string.Empty;
    [ObservableProperty] private string statusMessage = string.Empty;
    [ObservableProperty] private bool isError;
    [ObservableProperty] private bool hasStatusMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading;

    public string EquipmentFormTitle => SelectedEquipment is null ? "Add Equipment" : "Edit Equipment";
    public string EquipmentSaveText => SelectedEquipment is null ? "Add Equipment" : "Save Changes";
    public EquipmentViewModel(EquipmentBorrowingApiClient api) => _api = api;

    partial void OnSelectedEquipmentChanged(EquipmentRowViewModel? value)
    {
        EquipmentCode = value?.EquipmentCode ?? string.Empty;
        EquipmentName = value?.Name ?? string.Empty;
        EquipmentDescription = value?.Description ?? string.Empty;
        OnPropertyChanged(nameof(EquipmentFormTitle));
        OnPropertyChanged(nameof(EquipmentSaveText));
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var equipmentTask = _api.GetEquipmentAsync();
            var studentsTask = _api.GetStudentsAsync();
            await Task.WhenAll(equipmentTask, studentsTask);
            var selectedEquipmentId = SelectedEquipment?.Id;
            var selectedStudentId = SelectedStudent?.Id;

            Equipment.Clear();
            foreach (var item in await equipmentTask) Equipment.Add(new EquipmentRowViewModel(item));
            Students.Clear();
            foreach (var student in await studentsTask) Students.Add(student);

            SelectedEquipment = selectedEquipmentId is null
                ? null : Equipment.FirstOrDefault(item => item.Id == selectedEquipmentId);
            SelectedStudent = selectedStudentId is null
                ? null : Students.FirstOrDefault(student => student.Id == selectedStudentId);
        }
        catch (ApiClientException ex)
        {
            SetStatus(ex.Message, true);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task BorrowAsync()
    {
        if (IsBusy) return;
        if (SelectedStudent is null)
        {
            SetStatus("Please select a student.", true);
            return;
        }
        if (SelectedEquipment is null)
        {
            SetStatus("Please select a piece of equipment.", true);
            return;
        }
        if (ExpectedReturnDate is null)
        {
            SetStatus("Please choose an expected return date.", true);
            return;
        }

        IsBusy = true;
        try
        {
            await _api.BorrowAsync(new CreateBorrowingRequest(
                SelectedStudent.Id,
                SelectedEquipment.Id,
                DateOnly.FromDateTime(ExpectedReturnDate.Value.DateTime)));
            await LoadAsync();
            SetStatus("Equipment borrowed successfully.", false);
            EquipmentBorrowed?.Invoke();
        }
        catch (ApiClientException ex)
        {
            if (ex.OutcomeMayBeUnknown) await LoadAsync();
            SetStatus(ex.Message, true);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SaveEquipmentAsync()
    {
        if (IsBusy) return;
        if (string.IsNullOrWhiteSpace(EquipmentCode) || string.IsNullOrWhiteSpace(EquipmentName))
        {
            SetStatus("Equipment code and name are required.", true);
            return;
        }

        IsBusy = true;
        try
        {
            var request = new EquipmentWriteRequest(
                EquipmentCode.Trim(), EquipmentName.Trim(), Optional(EquipmentDescription));
            var selectedId = SelectedEquipment?.Id;
            if (selectedId is null)
                await _api.CreateEquipmentAsync(request);
            else
                await _api.UpdateEquipmentAsync(selectedId.Value, request);

            await LoadAsync();
            ClearEquipmentForm();
            SetStatus(selectedId is null ? "Equipment added." : "Equipment details updated.", false);
            EquipmentChanged?.Invoke();
        }
        catch (ApiClientException ex)
        {
            if (ex.OutcomeMayBeUnknown) await LoadAsync();
            SetStatus(ex.Message, true);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void ClearEquipmentForm()
    {
        SelectedEquipment = null;
        EquipmentCode = string.Empty;
        EquipmentName = string.Empty;
        EquipmentDescription = string.Empty;
    }

    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void SetStatus(string message, bool error)
    {
        StatusMessage = message;
        IsError = error;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }
}
