using Foothold.Core.Extensions;
using Foothold.Core.Service;
using System.Diagnostics;

namespace Foothold.Tests.Service {

  /// <summary>Paths only: nothing here has to exist, except for the link test.</summary>
  [TestClass]
  public sealed class FileGuardTests {
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "FootholdGuard", "proj");

    [DataTestMethod]
    [DataRow("src/main.cs")]
    [DataRow("appsettings.json")]
    [DataRow(".env.example")]
    [DataRow("environment.ts")]
    [DataRow("keys/KeyMap.cs")]
    [DataRow("src/../readme.md")]
    public void Allows(string relative) => Assert.IsNull(Check(relative), relative);

    [DataTestMethod]
    [DataRow(".env")]
    [DataRow("web/.ENV.production")]
    [DataRow("certs/site.PFX")]
    [DataRow("deploy/id_rsa")]
    [DataRow(".aws/config")]
    [DataRow("secrets.json")]
    [DataRow("src/../.env")]
    [DataRow("../other/readme.md")]
    [DataRow("../proj2/readme.md")]
    public void Blocks(string relative) => Assert.IsNotNull(Check(relative), relative);

    [TestMethod]
    public void AppKeys_AreBlockedEvenInsideAProject() =>
      Assert.IsNotNull(FileGuard.WhyBlocked(
        Path.Combine(AppPathExt.KeysAppPath, "key-1.xml"), [AppPathExt.CommonAppPath]));

    /// <summary>These open .env on NTFS under another name.</summary>
    [TestMethod]
    public void WindowsAliases_AreBlocked() {
      if (!OperatingSystem.IsWindows()) return;
      Assert.IsNotNull(Check(".env::$DATA"));
      Assert.IsNotNull(Check(".env."));
      Assert.IsNotNull(Check(".env "));
    }

    [TestMethod]
    public void Links_AreNotFollowed() {
      var root = Path.Combine(Path.GetTempPath(), "FootholdTests", Guid.NewGuid().ToString("N"));
      var outside = root + "-outside";
      var link = Path.Combine(root, "link");
      Directory.CreateDirectory(root);
      Directory.CreateDirectory(outside);
      try {
        LinkFolder(link, outside);
        Assert.IsNotNull(FileGuard.WhyBlocked(Path.Combine(link, "a.txt"), [root]));
      } finally {
        if (Directory.Exists(link)) Directory.Delete(link);     // the link itself, not what it points to
        Directory.Delete(root, recursive: true);
        Directory.Delete(outside, recursive: true);
      }
    }

    /// <summary>A junction on Windows, because a symbolic link there needs developer mode or an elevated prompt.</summary>
    private static void LinkFolder(string link, string target) {
      if (!OperatingSystem.IsWindows()) {
        Directory.CreateSymbolicLink(link, target);
        return;
      }
      using var mklink = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, target]) {
        CreateNoWindow = true
      })!;
      mklink.WaitForExit();
      Assert.AreEqual(0, mklink.ExitCode, "mklink /J failed.");
    }

    private static string? Check(string relative) => FileGuard.WhyBlocked(Path.Combine(Root, relative), [Root]);
  }
}
