using System.ComponentModel;
using System.Windows;
using ShiftTrack.App.ViewModels;

namespace ShiftTrack.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private bool _allowClose;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.RequestTaskInputFocus += (_, _) => TaskTitleTextBox.Focus();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        RestoreWindowPlacement();
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        if (_allowClose)
        {
            base.OnClosing(e);
            return;
        }

        e.Cancel = true;
        await _viewModel.OnApplicationClosingAsync(CaptureWindowSnapshot());
        _allowClose = true;
        Close();
    }

    private void RestoreWindowPlacement()
    {
        var settings = _viewModel.Settings;
        if (settings.WindowWidth is >= 420 and <= 1800)
        {
            Width = settings.WindowWidth.Value;
        }

        if (settings.WindowHeight is >= 420 and <= 1400)
        {
            Height = settings.WindowHeight.Value;
        }

        if (settings.WindowLeft is double left && settings.WindowTop is double top && IsOnScreen(left, top, Width, Height))
        {
            Left = left;
            Top = top;
        }
    }

    private WindowSnapshot CaptureWindowSnapshot()
    {
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        double? left = double.IsNaN(bounds.Left) ? null : bounds.Left;
        double? top = double.IsNaN(bounds.Top) ? null : bounds.Top;
        return new WindowSnapshot(bounds.Width, bounds.Height, left, top);
    }

    private static bool IsOnScreen(double left, double top, double width, double height)
    {
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

        var right = left + Math.Max(width, 120);
        var bottom = top + Math.Max(height, 120);

        return right > virtualLeft && left < virtualRight && bottom > virtualTop && top < virtualBottom;
    }
}
