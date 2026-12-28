using Foothold.Core.Entities;
using Foothold.Core.Extensions;

namespace Foothold.Core.Models {

  /// <summary>One ChangeLog row for a list, without its texts.</summary>
  public class ChangeDto {
    public long Id { get; set; }
    public int ItemId { get; set; }
    public int? ParentId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string Field { get; set; } = string.Empty;
    public int CommandId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    /// <summary>False for a password or a protected file: the change is known, the values are not.</summary>
    public bool HasText { get; set; }

    public string Tool => CommandId == ChangeLogExt.FromApp ? "app"
      : Enum.IsDefined((ACmd)CommandId) ? ((ACmd)CommandId).McpCode() : CommandId.ToString();
  }

  /// <summary>Differs from the last one whenever the unreviewed list does.</summary>
  public record ChangeMark(long LastId, int Count);

  public record ChangeTextDto(string? Before, string? After);
}
