using System.Security.Cryptography;
using System.Text;

namespace Foothold.Core.Service {

  /// <summary>
  /// Tells an agent's edit whether the text is still what the agent read. Line endings don't count, because
  /// agents only ever see \n. Not the same value as Item.ContentHash, which is taken over the raw text.
  /// </summary>
  public static class ContentHash {
    public static string Of(string text) =>
      Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TextFileWriter.ToLf(text))), 0, 6).ToLowerInvariant();
  }
}
