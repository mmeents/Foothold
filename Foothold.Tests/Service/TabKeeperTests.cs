using Foothold.Core.Service;

namespace Foothold.Tests.Service {

  [TestClass]
  public sealed class TabKeeperTests {
    // Tabs as an indent, inside a line and on a blank line, like the project's own ChangeLog.md.
    private const string InFile = "# Log\n - Add.\n - Readme. \t \n - Commands;\n\t- Replace\n\t- Append\n - Table\n\t\n### 1.5\n";
    private const string Shown = "# Log\r\n - Add.\r\n - Readme.   \r\n - Commands;\r\n  - Replace\r\n  - Append\r\n - Table\r\n  \r\n### 1.5\r\n";

    [TestMethod]
    public void OnlyTabsChanged_Fits() {
      Assert.IsTrue(TabKeeper.Fits(InFile, Shown));
      Assert.IsTrue(TabKeeper.Fits("a\nb", "a\r\nb"));
    }

    [TestMethod]
    public void AnythingElseChanged_DoesNotFit() {
      Assert.IsFalse(TabKeeper.Fits("a\u00a0b\n\tc", "a b\n  c"));
      Assert.IsFalse(TabKeeper.Fits("a  b\n\tc", "a b\n  c"));
      Assert.IsFalse(TabKeeper.Fits("a\n\tb\n", "a\n  b"));
    }

    [TestMethod]
    public void UntouchedLines_KeepTheirTabs() {
      Assert.AreEqual(InFile, TabKeeper.Restore(InFile, Shown, Shown));
      Check(" - Add.", " - Add Drag N Drop.\n - And more.");
      Check("# Log\n", "");
    }

    [TestMethod]
    public void EditedAndNewLines_KeepTheIndent() {
      Assert.AreEqual(InFile.Replace("- Append", "- Changed"), TabKeeper.Restore(InFile, Shown, Shown.Replace("- Append", "- Changed")));
      Assert.AreEqual(InFile.Replace("\t- Append\n", "\t- Append\n\t- New\n"),
        TabKeeper.Restore(InFile, Shown, Shown.Replace("  - Append\r\n", "  - Append\r\n  - New\r\n")));
      Assert.AreEqual(InFile.Replace("\t- Append\n", ""), TabKeeper.Restore(InFile, Shown, Shown.Replace("  - Append\r\n", "")));
    }

    private static void Check(string old, string text) =>
      Assert.AreEqual(InFile.Replace(old, text),
        TabKeeper.Restore(InFile, Shown, Shown.Replace(old.Replace("\n", "\r\n"), text.Replace("\n", "\r\n"))));
  }
}
