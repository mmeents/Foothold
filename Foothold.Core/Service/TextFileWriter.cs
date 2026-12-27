using System.Text;

namespace Foothold.Core.Service {

  /// <summary>
  /// Replaces the text of an existing file and keeps its encoding and line endings, so an edit to one line
  /// shows up in git as one line. A file with mixed line endings gets the kind it has most of.
  /// </summary>
  public static class TextFileWriter {

    public static async Task WriteAsync(string path, string text, CancellationToken ct = default) {
      var (old, encoding, problem) = await TextFileReader.ReadWithEncodingAsync(path, ct);
      if (old == null || encoding == null) throw new IOException(problem);

      if (encoding == Encoding.Latin1 && text.Any(c => c > 0xFF)) encoding = new UTF8Encoding(false);   // or they become "?"
      text = ToLf(text).Replace("\n", LineEnding(old));
      await File.WriteAllBytesAsync(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)], ct);
    }

    /// <summary>Equal apart from line endings.</summary>
    public static bool SameText(string a, string b) => ToLf(a) == ToLf(b);

    private static string ToLf(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    private static string LineEnding(string text) {
      var all = text.Count(c => c == '\n');
      if (all == 0) return Environment.NewLine;
      var crlf = 0;
      for (var at = text.IndexOf("\r\n", StringComparison.Ordinal); at >= 0;
           at = text.IndexOf("\r\n", at + 2, StringComparison.Ordinal)) crlf++;
      return crlf * 2 >= all ? "\r\n" : "\n";
    }
  }
}
