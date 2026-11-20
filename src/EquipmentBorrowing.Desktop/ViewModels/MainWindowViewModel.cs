using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public EquipmentViewModel EquipmentViewModel { get; }
    public BorrowingsViewModel BorrowingsViewModel { get; }
    public StudentsViewModel StudentsViewModel { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEquipmentActive))]
    [NotifyPropertyChangedFor(nameof(IsBorrowingsActive))]
    [NotifyPropertyChangedFor(nameof(IsStudentsActive))]
    private ViewModelBase currentViewModel;

    public bool IsEquipmentActive => CurrentViewModel == EquipmentViewModel;
    public bool IsBorrowingsActive => CurrentViewModel == BorrowingsViewModel;
    public bool IsStudentsActive => CurrentViewModel == StudentsViewModel;

    public MainWindowViewModel(
        EquipmentViewModel equipmentViewModel,
        BorrowingsViewModel borrowingsViewModel,
        StudentsViewModel studentsViewModel)
    {
        EquipmentViewModel = equipmentViewModel;
        BorrowingsViewModel = borrowingsViewModel;
        StudentsViewModel = studentsViewModel;

        currentViewModel = EquipmentViewModel;

        // Refresh Active Borrowings after a successful borrow.
        EquipmentViewModel.EquipmentBorrowed +=
            async () => await BorrowingsViewModel.LoadAsync();

        // Refresh Equipment after a successful return.
        BorrowingsViewModel.EquipmentReturned +=
            async () => await EquipmentViewModel.LoadAsync();

        // Keep selectors and views current after API mutations.
        StudentsViewModel.StudentChanged +=
            async () => await EquipmentViewModel.LoadAsync();
        EquipmentViewModel.EquipmentChanged +=
            async () => await BorrowingsViewModel.LoadAsync();

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await EquipmentViewModel.LoadAsync();
        await BorrowingsViewModel.LoadAsync();
        await StudentsViewModel.LoadAsync();
    }

    [RelayCommand]
    private async Task NavigateAsync(string destination)
    {
        CurrentViewModel = destination switch
        {
            "Equipment" => EquipmentViewModel,
            "Borrowings" => BorrowingsViewModel,
            "Students" => StudentsViewModel,
            _ => CurrentViewModel
        };

        if (CurrentViewModel == EquipmentViewModel)
            await EquipmentViewModel.LoadAsync();
        else if (CurrentViewModel == BorrowingsViewModel)
            await BorrowingsViewModel.LoadAsync();
        else if (CurrentViewModel == StudentsViewModel)
            await StudentsViewModel.LoadAsync();
    }
}
