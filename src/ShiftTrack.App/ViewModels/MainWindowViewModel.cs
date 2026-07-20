using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using ShiftTrack.App.Services;
using ShiftTrack.Core.Models;
using ShiftTrack.Core.Persistence;
using ShiftTrack.Core.Services;

namespace ShiftTrack.App.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly TimeTrackingService _trackingService;
    private readonly ReportService _reportService;
    private readonly IShiftRepository _shiftRepository;
    private readonly ISettingsRepository _settingsRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IUserDialogService _dialogService;
    private readonly IAppLogger _logger;
    private readonly DispatcherTimer _refreshTimer;
    private WorkShift? _currentShift;
    private AppSettings _settings = new();
    private string _newTaskTitle = string.Empty;
    private string _validationMessage = string.Empty;
    private bool _isAlwaysOnTop;

    public MainWindowViewModel(
        TimeTrackingService trackingService,
        ReportService reportService,
        IShiftRepository shiftRepository,
        ISettingsRepository settingsRepository,
        IReportRepository reportRepository,
        IUserDialogService dialogService,
        IAppLogger logger)
    {
        _trackingService = trackingService;
        _reportService = reportService;
        _shiftRepository = shiftRepository;
        _settingsRepository = settingsRepository;
        _reportRepository = reportRepository;
        _dialogService = dialogService;
        _logger = logger;

        StartShiftCommand = new AsyncRelayCommand(StartShiftAsync, () => !IsShiftActive);
        EndDayCommand = new AsyncRelayCommand(EndDayAsync, () => IsShiftActive);
        AddTaskCommand = new AsyncRelayCommand(AddTaskAsync, () => IsShiftActive && !string.IsNullOrWhiteSpace(NewTaskTitle));
        ToggleTopmostCommand = new AsyncRelayCommand(ToggleTopmostAsync);

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refreshTimer.Tick += (_, _) => RefreshDurations();
        _refreshTimer.Start();
    }

    public event EventHandler? RequestTaskInputFocus;

    public ObservableCollection<TaskItemViewModel> Tasks { get; } = [];
    public AppSettings Settings => _settings;
    public bool HasTasks => Tasks.Count > 0;
    public bool HasNoTasks => !HasTasks;
    public bool IsShiftActive => _currentShift is { IsClosed: false };
    public bool HasShift => _currentShift is not null;
    public string AppTitle => "ShiftTrack";
    public string PinButtonText => IsAlwaysOnTop ? "Pinned" : "Pin";
    public string ShiftStatusText => _currentShift is null
        ? "No active shift"
        : _currentShift.IsClosed
            ? "Shift closed"
            : IsEarlierDateShift
                ? $"Active - started {_currentShift.WorkDate:yyyy-MM-dd}"
                : "Active";

    public string ShiftStartText => _currentShift is null ? "-" : _currentShift.StartedAt.LocalDateTime.ToString("g");
    public string ShiftElapsedText => _currentShift is null ? "00:00:00" : DurationFormatter.Format(_trackingService.GetShiftElapsed(_currentShift));
    public bool IsEarlierDateShift => _currentShift is { IsClosed: false } && _currentShift.WorkDate != DateOnly.FromDateTime(DateTimeOffset.Now.LocalDateTime.Date);
    public bool HasValidationMessage => !string.IsNullOrWhiteSpace(ValidationMessage);

    public bool IsAlwaysOnTop
    {
        get => _isAlwaysOnTop;
        set
        {
            if (SetProperty(ref _isAlwaysOnTop, value))
            {
                OnPropertyChanged(nameof(PinButtonText));
            }
        }
    }

    public string NewTaskTitle
    {
        get => _newTaskTitle;
        set
        {
            if (SetProperty(ref _newTaskTitle, value))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    ValidationMessage = string.Empty;
                }

                RaiseCommandStates();
            }
        }
    }

    public string ValidationMessage
    {
        get => _validationMessage;
        private set
        {
            if (SetProperty(ref _validationMessage, value))
            {
                OnPropertyChanged(nameof(HasValidationMessage));
            }
        }
    }

    public ICommand StartShiftCommand { get; }
    public ICommand EndDayCommand { get; }
    public ICommand AddTaskCommand { get; }
    public ICommand ToggleTopmostCommand { get; }

    public async Task LoadAsync()
    {
        try
        {
            _settings = await _settingsRepository.LoadAsync();
            IsAlwaysOnTop = _settings.AlwaysOnTop;
            _currentShift = await _shiftRepository.GetActiveShiftAsync();

            if (_currentShift is not null)
            {
                _trackingService.RecoverAfterRestart(_currentShift);
                await _shiftRepository.SaveShiftAsync(_currentShift);
            }

            RebuildTaskViewModels();
            RefreshAll();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load application state.");
            _dialogService.ShowError("Startup problem", "ShiftTrack could not load saved data. Technical details were written to the local log.");
        }
    }

    public async Task SaveWindowStateAsync(WindowSnapshot snapshot)
    {
        try
        {
            _settings.AlwaysOnTop = IsAlwaysOnTop;
            _settings.WindowWidth = snapshot.Width;
            _settings.WindowHeight = snapshot.Height;
            _settings.WindowLeft = snapshot.Left;
            _settings.WindowTop = snapshot.Top;
            await _settingsRepository.SaveAsync(_settings);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to save window settings.");
        }
    }

    public async Task OnApplicationClosingAsync(WindowSnapshot snapshot)
    {
        try
        {
            if (_currentShift is { IsClosed: false })
            {
                _trackingService.PauseRunningTasks(_currentShift);
                await _shiftRepository.SaveShiftAsync(_currentShift);
            }

            await SaveWindowStateAsync(snapshot);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed during application shutdown.");
        }
    }

    private async Task StartShiftAsync()
    {
        try
        {
            _currentShift = _trackingService.StartShift();
            Tasks.Clear();
            await _shiftRepository.SaveShiftAsync(_currentShift);
            RefreshAll();
            RequestTaskInputFocus?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to start shift.");
            _dialogService.ShowError("Start shift failed", "The shift could not be started. Please try again.");
        }
    }

    private async Task EndDayAsync()
    {
        if (_currentShift is null || !_dialogService.Confirm("End day", "End this shift and generate the daily report?"))
        {
            return;
        }

        try
        {
            _trackingService.EndShift(_currentShift);
            await _shiftRepository.SaveShiftAsync(_currentShift);
            var report = _reportService.Generate(_currentShift);
            await _reportRepository.SaveReportAsync(report, _reportService.ToPlainText(report));
            RefreshAll();
            _dialogService.ShowReport(report);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to end day.");
            _dialogService.ShowError("End day failed", "The shift could not be closed. Technical details were written to the local log.");
        }
    }

    private async Task AddTaskAsync()
    {
        if (_currentShift is null)
        {
            ValidationMessage = "Start a shift before adding tasks.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewTaskTitle))
        {
            ValidationMessage = "Task title cannot be blank.";
            return;
        }

        try
        {
            var task = _trackingService.AddTask(_currentShift, NewTaskTitle);
            Tasks.Add(CreateTaskViewModel(task));
            NewTaskTitle = string.Empty;
            await _shiftRepository.SaveShiftAsync(_currentShift);
            RefreshAll();
            RequestTaskInputFocus?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to add task.");
            _dialogService.ShowError("Add task failed", "The task could not be saved. Please try again.");
        }
    }

    private async Task ToggleTopmostAsync()
    {
        IsAlwaysOnTop = !IsAlwaysOnTop;
        _settings.AlwaysOnTop = IsAlwaysOnTop;
        try
        {
            await _settingsRepository.SaveAsync(_settings);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to save always-on-top setting.");
            _dialogService.ShowError("Setting not saved", "The always-on-top preference could not be saved.");
        }
    }

    private async Task StartTaskAsync(TaskItemViewModel task)
    {
        await SaveAfterTaskChangeAsync(() => _trackingService.StartOrResumeTask(RequireShift(), task.Id), "The task could not be started.");
    }

    private async Task PauseTaskAsync(TaskItemViewModel task)
    {
        await SaveAfterTaskChangeAsync(() => _trackingService.PauseTask(RequireShift(), task.Id), "The task could not be paused.");
    }

    private async Task CompleteTaskAsync(TaskItemViewModel task)
    {
        await SaveAfterTaskChangeAsync(() => _trackingService.CompleteTask(RequireShift(), task.Id), "The task could not be completed.");
    }

    private async Task SaveTaskTitleAsync(TaskItemViewModel task)
    {
        await SaveAfterTaskChangeAsync(() => { }, "The task title could not be saved.");
    }

    private async Task DeleteTaskAsync(TaskItemViewModel task)
    {
        var shift = RequireShift();
        var hasTrackedTime = _trackingService.HasTrackedTime(task.Task);
        if (hasTrackedTime && !_dialogService.Confirm("Delete task", "This task has tracked time. Delete it permanently?"))
        {
            return;
        }

        try
        {
            if (task.Status == TaskTrackingStatus.Running)
            {
                _trackingService.PauseTask(shift, task.Id);
            }

            shift.Tasks.Remove(task.Task);
            Tasks.Remove(task);
            await _shiftRepository.DeleteTaskAsync(task.Id);
            RefreshAll();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete task.");
            _dialogService.ShowError("Delete failed", "The task could not be deleted. Please try again.");
        }
    }

    private async Task SaveAfterTaskChangeAsync(Action change, string userMessage)
    {
        if (_currentShift is null)
        {
            return;
        }

        try
        {
            change();
            await _shiftRepository.SaveShiftAsync(_currentShift);
            RefreshAll();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, userMessage);
            _dialogService.ShowError("Task update failed", userMessage);
        }
    }

    private WorkShift RequireShift()
    {
        return _currentShift ?? throw new InvalidOperationException("No active shift exists.");
    }

    private void RebuildTaskViewModels()
    {
        Tasks.Clear();
        if (_currentShift is null)
        {
            return;
        }

        foreach (var task in _currentShift.Tasks.OrderBy(t => t.CreatedAt))
        {
            Tasks.Add(CreateTaskViewModel(task));
        }
    }

    private TaskItemViewModel CreateTaskViewModel(ShiftTask task)
    {
        return new TaskItemViewModel(
            task,
            _trackingService,
            () => IsShiftActive,
            StartTaskAsync,
            PauseTaskAsync,
            CompleteTaskAsync,
            SaveTaskTitleAsync,
            DeleteTaskAsync);
    }

    private void RefreshDurations()
    {
        OnPropertyChanged(nameof(ShiftElapsedText));
        foreach (var task in Tasks)
        {
            task.Refresh();
        }
    }

    private void RefreshAll()
    {
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(HasShift));
        OnPropertyChanged(nameof(IsShiftActive));
        OnPropertyChanged(nameof(ShiftStatusText));
        OnPropertyChanged(nameof(ShiftStartText));
        OnPropertyChanged(nameof(ShiftElapsedText));
        OnPropertyChanged(nameof(IsEarlierDateShift));
        OnPropertyChanged(nameof(HasTasks));
        OnPropertyChanged(nameof(HasNoTasks));
        foreach (var task in Tasks)
        {
            task.Refresh();
        }

        RaiseCommandStates();
    }

    private void RaiseCommandStates()
    {
        (StartShiftCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (EndDayCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (AddTaskCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ToggleTopmostCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }
}
