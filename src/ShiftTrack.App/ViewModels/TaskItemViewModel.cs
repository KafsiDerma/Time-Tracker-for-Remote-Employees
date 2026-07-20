using System.Windows.Input;
using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.App.ViewModels;

public sealed class TaskItemViewModel : ObservableObject
{
    private readonly ShiftTask _task;
    private readonly TimeTrackingService _trackingService;
    private readonly Func<bool> _isShiftActive;
    private readonly Func<TaskItemViewModel, Task> _startAsync;
    private readonly Func<TaskItemViewModel, Task> _pauseAsync;
    private readonly Func<TaskItemViewModel, Task> _completeAsync;
    private readonly Func<TaskItemViewModel, Task> _saveTitleAsync;
    private readonly Func<TaskItemViewModel, Task> _deleteAsync;
    private bool _isEditing;
    private string _editableTitle;
    private string _validationMessage = string.Empty;

    public TaskItemViewModel(
        ShiftTask task,
        TimeTrackingService trackingService,
        Func<bool> isShiftActive,
        Func<TaskItemViewModel, Task> startAsync,
        Func<TaskItemViewModel, Task> pauseAsync,
        Func<TaskItemViewModel, Task> completeAsync,
        Func<TaskItemViewModel, Task> saveTitleAsync,
        Func<TaskItemViewModel, Task> deleteAsync)
    {
        _task = task;
        _trackingService = trackingService;
        _isShiftActive = isShiftActive;
        _startAsync = startAsync;
        _pauseAsync = pauseAsync;
        _completeAsync = completeAsync;
        _saveTitleAsync = saveTitleAsync;
        _deleteAsync = deleteAsync;
        _editableTitle = task.Title;

        StartCommand = new AsyncRelayCommand(() => _startAsync(this), () => CanStart);
        PauseCommand = new AsyncRelayCommand(() => _pauseAsync(this), () => CanPause);
        CompleteCommand = new AsyncRelayCommand(() => _completeAsync(this), () => CanComplete);
        EditCommand = new AsyncRelayCommand(EditOrSaveAsync, () => _isShiftActive() && Status != TaskTrackingStatus.Completed);
        DeleteCommand = new AsyncRelayCommand(() => _deleteAsync(this));
    }

    public ShiftTask Task => _task;
    public Guid Id => _task.Id;
    public string Title => _task.Title;
    public TaskTrackingStatus Status => _task.Status;
    public bool IsRunning => Status == TaskTrackingStatus.Running;
    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (SetProperty(ref _isEditing, value))
            {
                OnPropertyChanged(nameof(IsNotEditing));
                OnPropertyChanged(nameof(EditButtonText));
            }
        }
    }

    public bool IsNotEditing => !IsEditing;
    public string EditButtonText => IsEditing ? "Save" : "Edit";
    public string StartButtonText => Status == TaskTrackingStatus.NotStarted ? "Start" : "Resume";
    public string StatusText => Status switch
    {
        TaskTrackingStatus.NotStarted => "Not Started",
        TaskTrackingStatus.Running => "Running",
        TaskTrackingStatus.Paused => "Paused",
        TaskTrackingStatus.Completed => "Completed",
        _ => "Unknown"
    };

    public string DurationText => DurationFormatter.Format(_trackingService.GetTaskDuration(_task));
    public bool HasValidationMessage => !string.IsNullOrWhiteSpace(ValidationMessage);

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

    public string EditableTitle
    {
        get => _editableTitle;
        set
        {
            if (SetProperty(ref _editableTitle, value) && !string.IsNullOrWhiteSpace(value))
            {
                ValidationMessage = string.Empty;
            }
        }
    }

    public bool CanStart => _isShiftActive() && Status != TaskTrackingStatus.Running && Status != TaskTrackingStatus.Completed;
    public bool CanPause => _isShiftActive() && Status == TaskTrackingStatus.Running;
    public bool CanComplete => _isShiftActive() && Status != TaskTrackingStatus.Completed;

    public ICommand StartCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand CompleteCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }

    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StartButtonText));
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(IsRunning));
        RaiseCommandStates();
    }

    public void CancelEdit()
    {
        EditableTitle = _task.Title;
        IsEditing = false;
        ValidationMessage = string.Empty;
    }

    private async Task EditOrSaveAsync()
    {
        if (!IsEditing)
        {
            EditableTitle = _task.Title;
            IsEditing = true;
            return;
        }

        if (string.IsNullOrWhiteSpace(EditableTitle))
        {
            ValidationMessage = "Task title cannot be blank.";
            return;
        }

        _task.Title = EditableTitle.Trim();
        await _saveTitleAsync(this);
        IsEditing = false;
        ValidationMessage = string.Empty;
        Refresh();
    }

    private void RaiseCommandStates()
    {
        (StartCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (PauseCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (CompleteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (EditCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (DeleteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }
}
