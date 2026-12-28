namespace Foothold.Core.Service {

  public enum DiffKind { Same, Changed, Removed, Added }

  /// <summary>One row of a side by side view. A side with no line there has no number and an empty text.</summary>
  public sealed record DiffRow(int? LeftLine, string Left, int? RightLine, string Right, DiffKind Kind);

  /// <summary>Lines two texts up next to each other. Line endings don't count as a difference.</summary>
  public static class LineDiff {
    // Past this many added and removed lines the changed middle is shown as one block instead of being matched.
    private const int MaxSteps = 1500;

    public static List<DiffRow> Compare(string? before, string? after) {
      var left = Split(before);
      var right = Split(after);

      var start = 0;
      while (start < left.Length && start < right.Length && left[start] == right[start]) start++;
      var leftEnd = left.Length;
      var rightEnd = right.Length;
      while (leftEnd > start && rightEnd > start && left[leftEnd - 1] == right[rightEnd - 1]) { leftEnd--; rightEnd--; }

      var rows = new List<DiffRow>(Math.Max(left.Length, right.Length));
      int l = 0, r = 0;
      for (var i = 0; i < start; i++) AddSame();
      foreach (var (x, y) in Match(left.AsSpan(start, leftEnd - start), right.AsSpan(start, rightEnd - start))) {
        AddGap(start + x, start + y);
        AddSame();
      }
      AddGap(leftEnd, rightEnd);
      while (l < left.Length) AddSame();
      return rows;

      void AddSame() {
        rows.Add(new DiffRow(l + 1, left[l], r + 1, right[r], DiffKind.Same));
        l++;
        r++;
      }

      // Everything up to the next match: removed and added lines share a row while there are both.
      void AddGap(int toLeft, int toRight) {
        while (l < toLeft || r < toRight) {
          var hasLeft = l < toLeft;
          var hasRight = r < toRight;
          rows.Add(new DiffRow(
            hasLeft ? l + 1 : null, hasLeft ? left[l] : "",
            hasRight ? r + 1 : null, hasRight ? right[r] : "",
            hasLeft && hasRight ? DiffKind.Changed : hasLeft ? DiffKind.Removed : DiffKind.Added));
          if (hasLeft) l++;
          if (hasRight) r++;
        }
      }
    }

    private static string[] Split(string? text) => string.IsNullOrEmpty(text) ? [] : TextFileWriter.ToLf(text).Split('\n');

    /// <summary>Myers' diff: the pairs of equal lines that leave the fewest others, in order.</summary>
    private static List<(int Left, int Right)> Match(ReadOnlySpan<string> a, ReadOnlySpan<string> b) {
      var pairs = new List<(int, int)>();
      if (a.Length == 0 || b.Length == 0) return pairs;

      var max = Math.Min(a.Length + b.Length, MaxSteps);
      var mid = max + 1;
      var reach = new int[2 * max + 3];         // reach[mid + k]: how far down a diagonal k got
      var trace = new List<int[]>();            // reach before each step, only the part that step reads
      for (var d = 0; d <= max; d++) {
        trace.Add(reach.AsSpan(mid - d - 1, 2 * d + 3).ToArray());
        for (var k = -d; k <= d; k += 2) {
          var x = FromAbove(reach, mid, k, d) ? reach[mid + k + 1] : reach[mid + k - 1] + 1;
          var y = x - k;
          while (x < a.Length && y < b.Length && a[x] == b[y]) { x++; y++; }
          reach[mid + k] = x;
          if (x >= a.Length && y >= b.Length) return WalkBack(trace, a.Length, b.Length);
        }
      }
      return pairs;
    }

    private static List<(int Left, int Right)> WalkBack(List<int[]> trace, int x, int y) {
      var pairs = new List<(int, int)>();
      for (var d = trace.Count - 1; d >= 0; d--) {
        var mid = d + 1;
        var k = x - y;
        var from = FromAbove(trace[d], mid, k, d) ? k + 1 : k - 1;
        var fromX = trace[d][mid + from];
        var fromY = fromX - from;
        while (x > fromX && y > fromY && x > 0 && y > 0) pairs.Add((--x, --y));
        x = fromX;
        y = fromY;
      }
      pairs.Reverse();
      return pairs;
    }

    private static bool FromAbove(int[] reach, int mid, int k, int d) =>
      k == -d || (k != d && reach[mid + k - 1] < reach[mid + k + 1]);
  }
}
