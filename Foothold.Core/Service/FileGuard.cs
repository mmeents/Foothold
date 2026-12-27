using Foothold.Core.Extensions;

namespace Foothold.Core.Service {

  /// <summary>
  /// Decides whether a file's content may leave this machine through a tool. Unlike ScanFilter this is
  /// protection, so the lists are fixed in code: nothing an agent can edit changes them.
  /// </summary>
  public static class FileGuard {
    private static readonly HashSet<string> SecretFolders = new(StringComparer.OrdinalIgnoreCase) {
      ".ssh", ".aws", ".azure", ".gnupg"
    };
    private static readonly HashSet<string> SecretFiles = new(StringComparer.OrdinalIgnoreCase) {
      ".env", "secrets.json", "credentials", "credentials.json", ".credentials.json", ".git-credentials",
      ".netrc", "_netrc", ".npmrc", ".pgpass", "id_rsa", "id_dsa", "id_ecdsa", "id_ed25519"
    };
    private static readonly HashSet<string> SecretExts = new(StringComparer.OrdinalIgnoreCase) {
      ".pfx", ".p12", ".pem", ".key", ".ppk", ".snk", ".jks", ".keystore", ".kdbx", ".publishsettings"
    };
    // ".env.local" and ".env.production" hold secrets. These are the ones meant to be shared.
    private static readonly HashSet<string> SharedEnvFiles = new(StringComparer.OrdinalIgnoreCase) {
      ".env.example", ".env.sample", ".env.template"
    };

    /// <param name="roots">Project folders on this machine. The file has to be inside one of them.</param>
    /// <returns>Null when the file may be read, otherwise the reason it may not.</returns>
    public static string? WhyBlocked(string path, IEnumerable<string> roots) {
      if (!Path.IsPathFullyQualified(path)) return "The file path is not absolute.";
      var full = ScanFilter.Normalize(path);     // resolves "..", and on Windows trailing dots and short names

      // "x.env::$DATA" opens x.env on NTFS but wouldn't match a name below.
      if (OperatingSystem.IsWindows() && full.IndexOf(':', 2) >= 0) return "The file path is not a plain file path.";

      var root = roots.Select(ScanFilter.Normalize).Where(r => ScanFilter.IsUnder(full, r))
        .OrderByDescending(r => r.Length).FirstOrDefault();
      if (root == null) return "The file is not inside a project folder on this machine.";

      if (ScanFilter.IsUnder(full, ScanFilter.Normalize(AppPathExt.KeysAppPath))) return Protected;

      var parts = Path.GetRelativePath(root, full).Split('\\', '/');
      if (parts.SkipLast(1).Any(SecretFolders.Contains) || IsSecretName(parts[^1])) return Protected;

      // A link can point anywhere, so nothing between the root and the file may be one.
      for (var at = full; at != null && ScanFilter.IsUnder(at, root); at = Path.GetDirectoryName(at)) {
        FileSystemInfo entry = at == full ? new FileInfo(at) : new DirectoryInfo(at);
        if (entry.LinkTarget != null) return "The file is reached through a link, which is not followed.";
      }
      return null;
    }

    private const string Protected = "The file is protected: it can hold keys or passwords.";

    private static bool IsSecretName(string name) =>
      SecretFiles.Contains(name)
      || SecretExts.Contains(Path.GetExtension(name))
      || (name.StartsWith(".env.", StringComparison.OrdinalIgnoreCase) && !SharedEnvFiles.Contains(name));
  }
}
