using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;
using VictoryTool.Application.Diagnostics;

namespace VictoryTool.Desktop;

internal static class PackageFileAssociation
{
    private const string ApplicationName = "VictoryTool";
    private const string ProgId = "VictoryTool.CharacterPackage";
    private const string MimeType = "application/x-victorytool-vrchara";
    private const string DesktopFile = "com.victorytool.desktop.desktop";
    private const string MimeFile = "victorytool-vrchara.xml";

    internal static async Task RegisterAsync()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()) return;

        var executable = Environment.ProcessPath;
        var executableName = OperatingSystem.IsWindows() ? "VictoryTool.Desktop.exe" : "VictoryTool.Desktop";
        if (executable is null || !Path.GetFileName(executable).Equals(executableName, StringComparison.OrdinalIgnoreCase)
            || File.Exists(Path.Combine(Path.GetDirectoryName(executable)!, "VictoryTool.Desktop.dll")))
            return;

        try
        {
            await Task.Run(async () =>
            {
                if (OperatingSystem.IsWindows())
                    RegisterWindows(executable);
                else
                    await RegisterLinuxAsync(executable);
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or Win32Exception or SecurityException or InvalidOperationException)
        {
            GlobalLog.Error("package_file_association_registration_failed", exception);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void RegisterWindows(string executable)
    {
        string command = $"\"{executable}\" \"%1\"";
        var extension = PackageFileActivation.Extension;
        using var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes");
        using var application = classes.CreateSubKey($@"Applications\{Path.GetFileName(executable)}");
        application.SetValue("FriendlyAppName", ApplicationName);
        using (var open = application.CreateSubKey(@"shell\open\command"))
            open.SetValue("", command);
        using (var supported = application.CreateSubKey("SupportedTypes"))
            supported.SetValue(extension, "");

        using var package = classes.CreateSubKey(ProgId);
        package.SetValue("", "VictoryTool character package");
        using (var open = package.CreateSubKey(@"shell\open\command"))
            open.SetValue("", command);
        using (var choices = classes.CreateSubKey($@"{extension}\OpenWithProgids"))
            choices.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    private static async Task RegisterLinuxAsync(string executable)
    {
        string? configuredDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        string dataHome = Path.IsPathFullyQualified(configuredDataHome ?? "")
            ? configuredDataHome!
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        string mimePackage = Path.Combine(dataHome, "mime", "packages", MimeFile);
        var mime = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <mime-info xmlns="http://www.freedesktop.org/standards/shared-mime-info">
              <mime-type type="{MimeType}">
                <comment>VictoryTool character package</comment>
                <glob pattern="*{PackageFileActivation.Extension}"/>
              </mime-type>
            </mime-info>
            """;
        if (!File.Exists(mimePackage) || await File.ReadAllTextAsync(mimePackage) != mime
            || !File.Exists(Path.Combine(dataHome, "mime", "mime.cache")))
        {
            var stage = Directory.CreateTempSubdirectory("victorytool-mime-");
            try
            {
                var definition = Path.Combine(stage.FullName, MimeFile);
                await File.WriteAllTextAsync(definition, mime);
                await RunDesktopToolAsync("xdg-mime", dataHome, "install", "--mode", "user", definition);
            }
            finally
            {
                stage.Delete(recursive: true);
            }
        }

        // Exec applies desktop-entry string escaping and then argument escaping.
        var command = executable.Replace("\\", "\\\\\\\\").Replace("\"", "\\\\\\\"")
            .Replace("$", "\\\\$").Replace("`", "\\\\`").Replace("%", "%%")
            .Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        var entry = $"""
            [Desktop Entry]
            Type=Application
            Name={ApplicationName}
            Exec="{command}" %f
            MimeType={MimeType};
            Categories=Utility;
            Terminal=false
            """;
        var applications = Directory.CreateDirectory(Path.Combine(dataHome, "applications")).FullName;
        var path = Path.Combine(applications, DesktopFile);
        if (!File.Exists(path) || await File.ReadAllTextAsync(path) != entry)
        {
            var temporary = Path.Combine(applications, $"{DesktopFile}.{Guid.NewGuid():N}.tmp");
            try
            {
                await File.WriteAllTextAsync(temporary, entry);
                File.Move(temporary, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }

            try
            {
                await RunDesktopToolAsync("update-desktop-database", dataHome, applications);
            }
            catch (Win32Exception exception) when (exception.NativeErrorCode == 2)
            {
                // Some desktops discover user entries without this optional cache tool.
            }
        }
    }

    private static async Task RunDesktopToolAsync(string name, string dataHome, params string[] args)
    {
        var info = new ProcessStartInfo(name, args) { RedirectStandardOutput = true, RedirectStandardError = true };
        info.Environment["XDG_DATA_HOME"] = dataHome;
        using var process = Process.Start(info) ?? throw new IOException($"Could not start {name}.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw new IOException($"{name} timed out.");
        }
        await stdout;
        var details = await stderr;
        if (process.ExitCode != 0)
            throw new IOException($"{name} exited with code {process.ExitCode}: {details.Trim()}");
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
