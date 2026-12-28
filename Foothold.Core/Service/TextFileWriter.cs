using System.Text;

namespace Foothold.Core.Service {

  /// <summary>
  /// Changes the text of an existing file and keeps its encoding and its line endings, even mixed ones, so an
  /// edit to one line shows up in git as one line. New lines get the ending the file uses most.
  /// </summary>
  public static class TextFileWriter {

    public static Task WriteAsync(string path, string text, Func<string, string, Task>? beforeWrite = null,
      CancellationToken ct = default) => EditAsync(path, _ => text, beforeWrite, ct);

    /// <summary>
    /// Runs edit on the text, with \n line endings, and writes what it returns. The file stays locked in between,
    /// so of two agents editing at once the second gets an error instead of undoing the first. If edit throws,
    /// the file is untouched.
    /// </summary>
    /// <param name="beforeWrite">
    /// Gets the old and the new text, with the file's own line endings, when they differ. If it throws, the file is
    /// untouched too.
    /// </param>
    public static async Task EditAsync(string path, Func<string, string> edit,
        Func<string, string, Task>? beforeWrite = null, CancellationToken ct = default) {
      await using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 4096, useAsync: true);
      var (old, encoding, problem) = await TextFileReader.ReadWithEncodingAsync(path, ct);
      if (old == null || encoding == null) throw new IOException(problem);

      var text = Edit(old, edit);
      if (text == old) return;
      if (encoding == Encoding.Latin1 && text.Any(c => c > 0xFF)) encoding = new UTF8Encoding(false);   // or they become "?"

      byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];
      if (beforeWrite != null) await beforeWrite(old, text);
      await file.WriteAsync(bytes, CancellationToken.None);     // too late to cancel: half a file is worse
      file.SetLength(bytes.Length);
    }

    /// <summary>Equal apart from line endings.</summary>
    public static bool SameText(string a, string b) => ToLf(a) == ToLf(b);

    /// <summary>The same rules for a text that isn't in a file: edit sees \n, and the result keeps old's line endings.</summary>
    internal static string Edit(string old, Func<string, string> edit) => KeepLineEndings(old, ToLf(edit(ToLf(old))));

    internal static string ToLf(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    // Everything before the first change and after the last one is copied from old as it was.
    private static string KeepLineEndings(string old, string text) {
      var oldLf = ToLf(old);
      var start = oldLf.AsSpan().CommonPrefixLength(text);
      var most = Math.Min(oldLf.Length, text.Length) - start;
      var end = 0;
      while (end < most && oldLf[^(end + 1)] == text[^(end + 1)]) end++;

      return old[..RawIndex(old, start)]
        + text[start..^end].Replace("\n", LineEnding(old))
        + old[RawIndex(old, oldLf.Length - end)..];
    }

    // Where a position in the \n version of raw falls in raw itself.
    private static int RawIndex(string raw, int index) {
      var at = 0;
      for (; index > 0; index--) at += raw[at] == '\r' && at + 1 < raw.Length && raw[at + 1] == '\n' ? 2 : 1;
      return at;
    }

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
