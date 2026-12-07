using System.Windows;
using Rotula.App.ViewModels;

namespace Rotula.App.Views;

/// <summary>Edits the default value of every variable of the label. The values are stored by the caller only when the user presses OK.</summary>
public partial class VariableDefaultsWindow : DialogWindow
{
    private readonly VariableDefaultsViewModel _vm;

    /// <summary>Creates the window for the given variables.</summary>
    /// <param name="viewModel">The rows to show.</param>
    public VariableDefaultsWindow(VariableDefaultsViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        _vm.Accept();
        Close();
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();
}
