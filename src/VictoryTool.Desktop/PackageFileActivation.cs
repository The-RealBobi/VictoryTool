using System.ComponentModel;
using Avalonia.Threading;
using VictoryTool.Desktop.ViewModels;

namespace VictoryTool.Desktop;

internal sealed class PackageFileActivation : IDisposable
{
    internal const string Extension = ".vrchara";

    private readonly MainWindowViewModel viewModel;
    private readonly Action activateWindow;
    private readonly Queue<string> pending = new();
    private bool isInitialized;
    private bool isOpening;
    private bool isDisposed;

    internal PackageFileActivation(MainWindowViewModel viewModel, Action activateWindow)
    {
        this.viewModel = viewModel;
        this.activateWindow = activateWindow;
        viewModel.PropertyChanged += OnViewModelChanged;
    }

    internal static bool IsPackagePath(string? path) =>
        string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase);

    internal async Task InitializeAsync()
    {
        await viewModel.InitializeAsync();
        isInitialized = true;
        ScheduleOpen();
    }

    internal void RequestOpen(string? path)
    {
        if (path is null || !IsPackagePath(path)) return;
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => RequestOpen(path));
            return;
        }
        if (isDisposed || pending.Contains(path)) return;

        pending.Enqueue(path);
        ScheduleOpen();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(MainWindowViewModel.IsWorkspaceReady) or nameof(MainWindowViewModel.CanInteract))
            ScheduleOpen();
    }

    private bool CanOpen => !isDisposed && isInitialized && viewModel.IsWorkspaceReady && viewModel.CanInteract;

    private void ScheduleOpen()
    {
        if (!CanOpen || isOpening || pending.Count == 0) return;
        isOpening = true;
        Dispatcher.UIThread.Post(OpenPending);
    }

    private async void OpenPending()
    {
        try
        {
            while (CanOpen && pending.TryDequeue(out var path))
            {
                activateWindow();
                await viewModel.LoadModificationAsync(path);
            }
        }
        finally
        {
            isOpening = false;
            ScheduleOpen();
        }
    }

    public void Dispose()
    {
        isDisposed = true;
        viewModel.PropertyChanged -= OnViewModelChanged;
        pending.Clear();
    }
}
