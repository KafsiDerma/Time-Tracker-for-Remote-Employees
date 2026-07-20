using System.Windows;
using ShiftTrack.App.ViewModels;

namespace ShiftTrack.App;

public partial class ReportWindow : Window
{
    public ReportWindow(ReportViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.RequestClose += (_, _) => Close();
    }
}
