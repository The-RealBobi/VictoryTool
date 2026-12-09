using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using VictoryTool.Application.Diagnostics;
using VictoryTool.Desktop.ViewModels;
using VictoryTool.Desktop.Views;

namespace VictoryTool.Desktop;

public sealed partial class App : Avalonia.Application
{
    public override void Initialize()
    {
        GlobalLog.Info("avalonia_initializing");
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += OnUiUnhandledException;
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            GlobalLog.Info("desktop_lifetime_initialized", new Dictionary<string, object?>
            {
                ["lifetime"] = nameof(IClassicDesktopStyleApplicationLifetime),
            });
            var viewModel = MainWindowViewModel.CreateDesktopDefault();
            var window = new MainWindow { DataContext = viewModel };
            var fileActivation = new PackageFileActivation(viewModel, window.Activate);
            desktop.MainWindow = window;
            fileActivation.RequestOpen(desktop.Args?.FirstOrDefault(PackageFileActivation.IsPackagePath));

            var lifetime = this.TryGetFeature<IActivatableLifetime>();
            if (lifetime is not null) lifetime.Activated += OpenFile;
            window.Opened += InitializeWindow;
            window.Closed += (_, _) =>
            {
                if (lifetime is not null) lifetime.Activated -= OpenFile;
                fileActivation.Dispose();
            };

            async void InitializeWindow(object? sender, EventArgs args)
            {
                window.Opened -= InitializeWindow;
                _ = PackageFileAssociation.RegisterAsync();
                await fileActivation.InitializeAsync();
            }

            void OpenFile(object? sender, ActivatedEventArgs args)
            {
                if (args is FileActivatedEventArgs files)
                    fileActivation.RequestOpen(files.Files.Select(file => file.TryGetLocalPath())
                        .FirstOrDefault(PackageFileActivation.IsPackagePath));
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void OnUiUnhandledException(
        object? sender,
        DispatcherUnhandledExceptionEventArgs args) =>
        GlobalLog.Error("ui_unhandled_exception", args.Exception);
}
