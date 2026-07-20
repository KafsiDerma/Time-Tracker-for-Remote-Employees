using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ShiftTrack.App.Services;
using ShiftTrack.App.ViewModels;
using ShiftTrack.Core.Persistence;
using ShiftTrack.Core.Services;
using ShiftTrack.Infrastructure.Diagnostics;
using ShiftTrack.Infrastructure.Persistence;

namespace ShiftTrack.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddSingleton<AppDataPaths>();
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IAppLogger, FileLogger>();
        services.AddSingleton<TimeTrackingService>();
        services.AddSingleton<ReportService>();
        services.AddSingleton<CsvExportService>();
        services.AddSingleton<IShiftRepository, ShiftRepository>();
        services.AddSingleton<ISettingsRepository, SettingsRepository>();
        services.AddSingleton<IReportRepository, ReportRepository>();
        services.AddSingleton<IUserDialogService, WpfDialogService>();
        services.AddTransient<MainWindowViewModel>();

        _serviceProvider = services.BuildServiceProvider();

        try
        {
            await _serviceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
            var viewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();
            await viewModel.LoadAsync();
            var window = new MainWindow(viewModel);
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            try
            {
                _serviceProvider.GetService<IAppLogger>()?.Error(ex, "Application startup failed.");
            }
            catch
            {
                // Ignore secondary startup logging failures.
            }

            MessageBox.Show(
                "ShiftTrack could not start because local data could not be initialized. Technical details were written to the local log when possible.",
                "ShiftTrack startup failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
