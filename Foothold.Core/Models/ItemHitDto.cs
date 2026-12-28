namespace Foothold.Core.Models {

  /// <summary>One line in a list of items. GetItemQuery has the rest.</summary>
  public class ItemHitDto {
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? MachineName { get; set; }
    public string? FilePath { get; set; }
    public int NodeCount { get; set; }
  }

  public class ItemHitsDto {
    /// <summary>How many matched in all.</summary>
    public int Total { get; set; }
    /// <summary>Where the next page starts, or null when Items reaches the last match.</summary>
    public int? Next { get; set; }
    /// <summary>Says so when these only come close to what was asked for.</summary>
    public string? Note { get; set; }
    public List<ItemHitDto> Items { get; set; } = [];
  }
}
