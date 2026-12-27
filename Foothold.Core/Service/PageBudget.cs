using System.Text.Json;

namespace Foothold.Core.Service {

  /// <summary>
  /// Counts what a response costs once it is JSON, where a quote or a line break takes more than one
  /// character. Sizes use the default encoder, which escapes the most, so the estimate errs on the safe side.
  /// </summary>
  public sealed class PageBudget(int chars) {
    public int Left { get; private set; } = chars;

    /// <summary>Takes the cost of value if it fits, keeping `reserve` characters free.</summary>
    public bool TryTake<T>(T value, int reserve = 0) {
      var cost = JsonSerializer.Serialize(value).Length + 1;     // + 1 for the comma, or the second half of \n
      if (cost > Left - reserve) return false;
      Left -= cost;
      return true;
    }

    /// <summary>
    /// The lines from startLine (1 based) that fit, and the number of the last one. A first line too long for
    /// a page is cut, so paging always moves forward.
    /// </summary>
    public (string Text, int EndLine, bool IsCut) TakeLines(IReadOnlyList<string> lines, int startLine, int maxLines) {
      var end = startLine - 1;
      while (end < lines.Count && end - startLine + 1 < maxLines && TryTake(lines[end])) end++;
      if (end >= startLine || startLine > lines.Count) {
        return (string.Join('\n', lines.Skip(startLine - 1).Take(end - startLine + 1)), end, false);
      }

      var cut = Cut(lines[startLine - 1], Left / 6 - 1);         // one character escapes to 6 at most
      TryTake(cut);
      return (cut, startLine, true);
    }

    /// <summary>Shortens text without splitting an emoji or other surrogate pair.</summary>
    public static string Cut(string text, int length) {
      if (text.Length <= length) return text;
      length = Math.Max(length, 0);
      if (length > 0 && char.IsHighSurrogate(text[length - 1])) length--;
      return text[..length];
    }

    /// <summary>Splits on \r\n, \n or \r. A line break at the very end does not add an empty line.</summary>
    public static List<string> SplitLines(string text) {
      var lines = new List<string>();
      using var reader = new StringReader(text);
      while (reader.ReadLine() is { } line) lines.Add(line);
      return lines;
    }
  }
}
