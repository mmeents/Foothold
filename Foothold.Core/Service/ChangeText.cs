using System.IO.Compression;
using System.Text;

namespace Foothold.Core.Service {

  /// <summary>How ChangeLog stores a text: UTF-8, gzipped. Null stays null.</summary>
  public static class ChangeText {
    public static byte[]? Pack(string? text) {
      if (text == null) return null;
      using var packed = new MemoryStream();
      using (var zip = new GZipStream(packed, CompressionLevel.Optimal)) zip.Write(Encoding.UTF8.GetBytes(text));
      return packed.ToArray();
    }

    public static string? Unpack(byte[]? packed) {
      if (packed == null) return null;
      using var zip = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
      using var text = new MemoryStream();
      zip.CopyTo(text);
      return Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length);
    }
  }
}
