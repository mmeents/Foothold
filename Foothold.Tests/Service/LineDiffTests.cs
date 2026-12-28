using Foothold.Core.Service;

namespace Foothold.Tests.Service {

  [TestClass]
  public sealed class LineDiffTests {

    [TestMethod]
    public void Compare_LinesUpWhatStayedTheSame() {
      Check("a\nb\nc", "a\nb\nc", "1a=1a 2b=2b 3c=3c");
      Check("a\r\nb", "a\nb", "1a=1a 2b=2b");               // line endings aren't a difference
      Check("a\nb\nc", "a\nx\nc", "1a=1a 2b~2x 3c=3c");
      Check("a\nc", "a\nb\nc", "1a=1a +2b 2c=3c");
      Check("a\nb\nc", "a\nc", "1a=1a 2b- 3c=2c");
      Check("a\nb\nc\nd", "x\nb\ny\nz\nd", "1a~1x 2b=2b 3c~3y +4z 4d=5d");
      Check(null, "a", "+1a");
      Check("a", "", "1a-");
      Check("", null, "");
    }

    /// <summary>Whatever it matches, both texts have to be there in full and in order.</summary>
    [TestMethod]
    public void Compare_LosesNothing() {
      var random = new Random(1);
      for (var n = 0; n < 2000; n++) Keeps(Text(random.Next(1, 30)), Text(random.Next(1, 30)));
      Keeps(string.Join("\n", Enumerable.Range(0, 5000)), string.Join("\n", Enumerable.Range(9000, 5000)));   // too much to match

      string Text(int lines) => string.Join("\n", Enumerable.Range(0, lines).Select(_ => "line " + random.Next(5)));

      static void Keeps(string before, string after) {
        var rows = LineDiff.Compare(before, after);
        Assert.AreEqual(before, string.Join("\n", rows.Where(r => r.LeftLine != null).Select(r => r.Left)));
        Assert.AreEqual(after, string.Join("\n", rows.Where(r => r.RightLine != null).Select(r => r.Right)));
        Assert.IsTrue(rows.All(r => r.Kind != DiffKind.Same || r.Left == r.Right));
      }
    }

    private static void Check(string? before, string? after, string expected) =>
      Assert.AreEqual(expected, string.Join(" ", LineDiff.Compare(before, after).Select(r => r.Kind switch {
        DiffKind.Same => $"{r.LeftLine}{r.Left}={r.RightLine}{r.Right}",
        DiffKind.Changed => $"{r.LeftLine}{r.Left}~{r.RightLine}{r.Right}",
        DiffKind.Removed => $"{r.LeftLine}{r.Left}-",
        _ => $"+{r.RightLine}{r.Right}"
      })));
  }
}
