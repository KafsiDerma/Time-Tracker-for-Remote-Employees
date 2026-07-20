using System.Windows;
using Microsoft.Win32;
using ShiftTrack.App.ViewModels;
using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.App.Services;

public sealed class WpfDialogService : IUserDialogService
{
    private readonly CsvExportService _csvExportService;
    private readonly ReportService _reportService;

    public WpfDialogService(CsvExportService csvExportService, ReportService reportService)
    {
        _csvExportService = csvExportService;
        _reportService = reportService;
    }

    public bool Confirm(string title, string message)
    {
        return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public string? PickCsvSavePath(DateOnly workDate)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export report",
            FileName = $"ShiftTrack-{workDate:yyyy-MM-dd}.csv",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = ".csv",
            AddExtension = true,
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void CopyToClipboard(string text)
    {
        Clipboard.SetText(text);
    }

    public void ShowReport(DailyReport report)
    {
        var viewModel = new ReportViewModel(report, _csvExportService, _reportService, this);
        var window = new ReportWindow(viewModel)
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}
