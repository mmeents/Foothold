namespace Foothold.Core.Models {

  /// <summary>A file or folder that a tool just made.</summary>
  public class AddedItemDto {
    public int Id { get; set; }
    public int ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    /// <summary>Files only: expectedHash for the first edit.</summary>
    public string? ContentHash { get; set; }
    public int? TotalLines { get; set; }
    public string? Note { get; set; }
  }
}
