using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using ShiftTrack.App.Services;
using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.App.ViewModels;

public sealed class ReportViewModel : ObservableObject
{
    private readonly DailyReport _report;
    private readonly CsvExportService _csvExportService;
    private readonly ReportService _reportService;
    private readonly IUserDialogService _dialogService;

    public ReportViewModel(
        DailyReport report,
        CsvExportService csvExportService,
        ReportService reportService,
        IUserDialogService dialogService)
    {
        _report = report;
        _csvExportService = csvExportService;
        _reportService = reportService;
        _dialogService = dialogService;
        Tasks = new ObservableCollection<ReportTaskRowViewModel>(report.Tasks.Select(t => new ReportTaskRowViewModel(t)));
        CopyCommand = new RelayCommand(Copy);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        CloseCommand = new RelayCommand(() => RequestClose?.Invoke(this, EventArgs.Empty));
    }

    public event EventHandler? RequestClose;

    public string WorkDate => _report.WorkDate.ToString("yyyy-MM-dd");
    public string ShiftStart => _report.ShiftStartedAt.LocalDateTime.ToString("g");
    public string ShiftEnd => _report.ShiftEndedAt.LocalDateTime.ToString("g");
    public string ShiftDuration => DurationFormatter.Format(_report.ShiftDuration);
    public string TotalTrackedTime => DurationFormatter.Format(_report.TotalTrackedTime);
    public string UntrackedTime => DurationFormatter.Format(_report.UntrackedTime);
    public ObservableCollection<ReportTaskRowViewModel> Tasks { get; }
    public ICommand CopyCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand CloseCommand { get; }

    private void Copy()
    {
        try
        {
            _dialogService.CopyToClipboard(_reportService.ToPlainText(_report));
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Copy failed", $"The report could not be copied to the clipboard. {ex.Message}");
        }
    }

    private async Task ExportAsync()
    {
        var path = _dialogService.PickCsvSavePath(_report.WorkDate);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var csv = _csvExportService.CreateCsv(_report);
            await File.WriteAllTextAsync(path, csv);
            _dialogService.ShowInfo("Export complete", "The report was exported successfully.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _dialogService.ShowError("Export failed", $"The CSV file could not be saved. {ex.Message}");
        }
    }
}
