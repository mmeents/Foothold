using System.Text;

namespace Foothold.Core.Service {

  /// <summary>Reads a whole text file. Problems come back as a sentence, since they are ordinary answers here.</summary>
  public static class TextFileReader {
    public const int MaxBytes = 10 * 1024 * 1024;

    public static async Task<(string? Text, string? Problem)> ReadAsync(string path, CancellationToken ct = default) {
      var (text, _, problem) = await ReadWithEncodingAsync(path, ct);
      return (text, problem);
    }

    /// <summary>Encoding writes the text back the way it was found, byte order mark included.</summary>
    public static async Task<(string? Text, Encoding? Encoding, string? Problem)> ReadWithEncodingAsync(
        string path, CancellationToken ct = default) {
      try {
        // Shares everything, so a file that an editor or a build has open can still be read.
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
          FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
        if (stream.Length > MaxBytes) return (null, null, $"The file is over {MaxBytes / 1024 / 1024} MB, too large to read.");

        var bytes = new byte[stream.Length];
        var count = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, ct);
        return Decode(bytes.AsSpan(0, count));
      } catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) {
        return (null, null, "The file is no longer on disk.");
      } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
        return (null, null, $"The file could not be read: {ex.Message}");
      }
    }

    private static (string?, Encoding?, string?) Decode(ReadOnlySpan<byte> bytes) {
      // UTF-16 is full of zero bytes, so look for its mark before treating those as binary. SSMS saves this way.
      foreach (var utf16 in new[] { Encoding.Unicode, Encoding.BigEndianUnicode }) {
        if (bytes.StartsWith(utf16.Preamble)) return (utf16.GetString(bytes[2..]), utf16, null);
      }
      if (bytes[..Math.Min(bytes.Length, 8000)].Contains((byte)0)) return (null, null, "The file is binary.");

      var hasMark = bytes.StartsWith(Encoding.UTF8.Preamble);
      if (hasMark) bytes = bytes[3..];
      try {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: hasMark, throwOnInvalidBytes: true);
        return (utf8.GetString(bytes), utf8, null);
      } catch (DecoderFallbackException) {
        return (Encoding.Latin1.GetString(bytes), Encoding.Latin1, null);     // older files saved in a Windows code page
      }
    }
  }
}
