using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public EquipmentViewModel EquipmentViewModel { get; }
    public BorrowingsViewModel BorrowingsViewModel { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEquipmentActive))]
    [NotifyPropertyChangedFor(nameof(IsBorrowingsActive))]
    private ViewModelBase currentViewModel;

    public bool IsEquipmentActive => CurrentViewModel == EquipmentViewModel;
    public bool IsBorrowingsActive => CurrentViewModel == BorrowingsViewModel;

    public MainWindowViewModel(EquipmentViewModel equipmentViewModel, BorrowingsViewModel borrowingsViewModel)
    {
        EquipmentViewModel = equipmentViewModel;
        BorrowingsViewModel = borrowingsViewModel;
        currentViewModel = EquipmentViewModel;

        // Navigation must not lose application state: a successful borrow
        // should refresh the Active Borrowings list, and a successful
        // return should refresh the Equipment list, even before the user
        // navigates there.
        EquipmentViewModel.EquipmentBorrowed += async () => await BorrowingsViewModel.LoadAsync();
        BorrowingsViewModel.EquipmentReturned += async () => await EquipmentViewModel.LoadAsync();

        _ = EquipmentViewModel.LoadAsync();
        _ = BorrowingsViewModel.LoadAsync();
    }

    [RelayCommand]
    private void Navigate(string destination)
    {
        CurrentViewModel = destination switch
        {
            "Equipment" => EquipmentViewModel,
            "Borrowings" => BorrowingsViewModel,
            _ => CurrentViewModel
        };
    }
}
