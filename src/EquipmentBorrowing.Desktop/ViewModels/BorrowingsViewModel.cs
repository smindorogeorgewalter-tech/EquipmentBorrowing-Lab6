using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Desktop.Services;
using System.Collections.ObjectModel;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class BorrowingsViewModel : ViewModelBase
{
    private readonly EquipmentBorrowingApiClient _api;

    public event Action? EquipmentReturned;
    public ObservableCollection<BorrowingRowViewModel> Borrowings { get; } = new();
    public IReadOnlyList<string> StatusOptions { get; } = ["All", "Active", "Returned"];
    public IReadOnlyList<string> SortOptions { get; } = ["Borrow date", "Due date"];
    public IReadOnlyList<string> DirectionOptions { get; } = ["Oldest first", "Newest first"];

    [ObservableProperty] private BorrowingRowViewModel? selectedBorrowing;
    [ObservableProperty] private string search = string.Empty;
    [ObservableProperty] private string statusFilter = "All";
    [ObservableProperty] private string sortField = "Borrow date";
    [ObservableProperty] private string sortDirection = "Oldest first";
    [ObservableProperty] private string statusMessage = string.Empty;
    [ObservableProperty] private bool isError;
    [ObservableProperty] private bool hasStatusMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading;

    public BorrowingsViewModel(EquipmentBorrowingApiClient api) => _api = api;

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var rows = await _api.GetBorrowingsAsync(Search, StatusFilter,
                SortField == "Due date" ? "expectedReturnDate" : "borrowedDate",
                SortDirection == "Newest first" ? "desc" : "asc");
            var selectedId = SelectedBorrowing?.Id;
            Borrowings.Clear();
            foreach (var row in rows) Borrowings.Add(new BorrowingRowViewModel(row));
            SelectedBorrowing = selectedId is null ? null : Borrowings.FirstOrDefault(row => row.Id == selectedId);
        }
        catch (ApiClientException ex)
        {
            SetStatus(ex.Message, true);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try { await LoadAsync(); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ReturnAsync()
    {
        if (IsBusy) return;
        if (SelectedBorrowing is null)
        {
            SetStatus("Please select a borrowing to return.", true);
            return;
        }
        if (!SelectedBorrowing.IsActive)
        {
            SetStatus("This borrowing has already been returned.", true);
            return;
        }

        IsBusy = true;
        try
        {
            await _api.ReturnAsync(SelectedBorrowing.Id);
            await LoadAsync();
            SetStatus("Equipment returned successfully.", false);
            EquipmentReturned?.Invoke();
        }
        catch (ApiClientException ex)
        {
            if (ex.OutcomeMayBeUnknown) await LoadAsync();
            SetStatus(ex.Message, true);
        }
        finally { IsBusy = false; }
    }

    private void SetStatus(string message, bool error)
    {
        StatusMessage = message;
        IsError = error;
        HasStatusMessage = !string.IsNullOrWhiteSpace(message);
    }
}
