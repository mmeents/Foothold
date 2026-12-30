namespace Foothold.Core.Service {

  /// <summary>
  /// The app's text editor turns every tab into spaces when it loads a text. This puts the tabs back on saving, so
  /// only the lines that were really edited change.
  /// </summary>
  public static class TabKeeper {

    /// <summary>True when tabs are all that the editor changed, so that Restore can undo it.</summary>
    /// <param name="file">The text as it is in the file.</param>
    /// <param name="shown">The same text as the editor holds it after loading.</param>
    public static bool Fits(string file, string shown) {
      if (TextFileWriter.SameText(file, shown)) return true;
      var from = Lines(file);
      var to = Lines(shown);
      return from.Length == to.Length && from.Zip(to).All(p => p.First == p.Second
        || (p.First.Contains('\t') && WithoutSpace(p.First) == WithoutSpace(p.Second)));
    }

    /// <summary>
    /// The edited text with the file's tabs. A line that wasn't edited comes back as it is in the file. One that was
    /// keeps its indent, and a new line gets the indent of the nearest line above it that looks the same. Tabs
    /// further on in an edited line stay spaces.
    /// </summary>
    public static string Restore(string file, string shown, string edited) {
      if (!file.Contains('\t') || TextFileWriter.SameText(file, shown)) return edited;
      var original = Lines(file);
      var indents = new Dictionary<string, string>();          // as shown, and as it is in the file
      var result = new List<string>();
      foreach (var row in LineDiff.Compare(shown, edited)) {
        var old = row.LeftLine is int line ? original[line - 1] : null;
        if (old != null && !string.IsNullOrWhiteSpace(old)) indents[Indent(row.Left)] = Indent(old);
        if (row.RightLine == null) continue;                   // a deleted line
        if (old != null && row.Left == row.Right) {
          result.Add(old);
          continue;
        }
        var indent = Indent(row.Right);
        var isBlank = indent.Length == row.Right.Length;
        result.Add(isBlank ? row.Right : indents.GetValueOrDefault(indent, indent) + row.Right[indent.Length..]);
      }
      return string.Join('\n', result);
    }

    private static string[] Lines(string text) => TextFileWriter.ToLf(text).Split('\n');

    private static string Indent(string line) => line[..^line.TrimStart(' ', '\t').Length];

    private static string WithoutSpace(string line) => line.Replace(" ", "").Replace("\t", "");
  }
}
