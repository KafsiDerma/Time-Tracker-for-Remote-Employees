using ShiftTrack.App.ViewModels;
using ShiftTrack.Core.Models;

namespace ShiftTrack.App.Services;

public interface IUserDialogService
{
    bool Confirm(string title, string message);
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
    string? PickCsvSavePath(DateOnly workDate);
    void CopyToClipboard(string text);
    void ShowReport(DailyReport report);
}
