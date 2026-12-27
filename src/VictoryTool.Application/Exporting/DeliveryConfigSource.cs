using VictoryTool.Application.Profiles;

namespace VictoryTool.Application.Exporting;

internal static class DeliveryConfigSource
{
    private const string Prefix = "delivery_config_";
    private const string Extension = ".cfg.bin";
    private const string Pattern = Prefix + "*" + Extension;
    internal const string RelativePattern = "common/gamedata/post/" + Pattern;

    internal static string? Resolve(GameDumpProfile profile)
    {
        var directory = Path.Combine(profile.GameDataPath, "post");
        if (!Directory.Exists(directory)) return null;

        var candidates = Directory.GetFiles(directory, Pattern, SearchOption.TopDirectoryOnly);
        if (candidates.Length <= 1) return candidates.SingleOrDefault();

        Version? newestVersion = null;
        string? newestPath = null;
        foreach (var path in candidates)
        {
            var name = Path.GetFileName(path);
            var suffix = name.AsSpan(Prefix.Length, name.Length - Prefix.Length - Extension.Length);
            if (!Version.TryParse(suffix, out var version) || version.Revision < 0)
                return null;

            var comparison = version.CompareTo(newestVersion);
            if (comparison < 0) continue;
            newestPath = comparison == 0 ? null : path;
            newestVersion = version;
        }
        return newestPath;
    }
}
