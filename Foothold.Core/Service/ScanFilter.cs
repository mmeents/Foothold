using Foothold.Core.Extensions;

namespace Foothold.Core.Service {

  /// <summary>
  /// What the watcher and the scanner both ignore, for one project folder. This is noise reduction, not
  /// security: agents can edit the properties it is built from.
  /// Built-in names always apply. The IgnoreFolders / IgnoreFiles / IgnoreExts properties add to them, and
  /// "!name" takes a built-in back out. Entries are separated by commas, semicolons or new lines.
  /// </summary>
  public sealed class ScanFilter {
    private static readonly string[] BuiltInFolders =
      [".git", ".vs", ".idea", "bin", "obj", "node_modules", "dist", ".angular", "TestResults"];
    private static readonly string[] BuiltInFiles = ["Thumbs.db", "desktop.ini", ".DS_Store"];
    private static readonly string[] BuiltInExts = [".log", ".tmp", ".temp", ".bak", ".cache", ".suo", ".user"];

    // Always skipped. App writes its own logs here, so watching them would make every scan trigger another.
    // Exact paths, so a project that has its own "Logs" or "Keys" source folder still gets scanned.
    private static readonly string[] FixedPaths = [AppPathExt.LogsAppPath, AppPathExt.KeysAppPath];

    private readonly HashSet<string> _folders;
    private readonly HashSet<string> _files;
    private readonly HashSet<string> _exts;

    private ScanFilter(HashSet<string> folders, HashSet<string> files, HashSet<string> exts) {
      _folders = folders;
      _files = files;
      _exts = exts;
    }

    /// <summary>Takes the raw property values. Null or blank means built-ins only.</summary>
    public static ScanFilter Create(string? folders, string? files, string? exts) => new(
      Build(BuiltInFolders, folders, n => n.Trim('\\', '/')),
      Build(BuiltInFiles, files, n => n),
      Build(BuiltInExts, exts, n => "." + n.TrimStart('*', '.')));

    private static HashSet<string> Build(string[] builtIn, string? value, Func<string, string> clean) {
      var set = new HashSet<string>(builtIn, StringComparer.OrdinalIgnoreCase);
      var entries = (value ?? "").Split([',', ';', '\r', '\n'],
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
      foreach (var entry in entries) {
        var remove = entry[0] == '!';
        var name = clean(remove ? entry[1..].Trim() : entry);
        if (name is "" or ".") continue;
        if (remove) set.Remove(name); else set.Add(name);
      }
      return set;
    }

    /// <param name="isFolder">Null when unknown, as in a watcher event for something already deleted.</param>
    public bool IsSkipped(string root, string path, bool? isFolder = null) {
      if (FixedPaths.Any(f => path.Equals(f, StringComparison.OrdinalIgnoreCase) || IsUnder(path, f))) return true;

      var parts = Path.GetRelativePath(root, path).Split('\\', '/');
      if (parts.SkipLast(1).Any(_folders.Contains)) return true;     // whole names: "obj" must not match "Objects"

      var name = parts[^1];
      return (isFolder != false && _folders.Contains(name))
          || (isFolder != true && (_files.Contains(name) || _exts.Contains(Path.GetExtension(name))));
    }

    #region Path helpers
    public static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    public static string AsPrefix(string dir) =>
      Path.EndsInDirectorySeparator(dir) ? dir : dir + Path.DirectorySeparatorChar;

    public static bool IsUnder(string path, string dir) =>
      path.StartsWith(AsPrefix(dir), StringComparison.OrdinalIgnoreCase);
    #endregion
  }

}
