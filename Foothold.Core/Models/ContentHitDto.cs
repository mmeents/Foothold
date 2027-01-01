namespace Foothold.Core.Models {

  /// <summary>One item whose content has the text, and the first lines it is on.</summary>
  public class ContentHitDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    /// <summary>Id and name of what it is under, for an item in the database. A file has its path.</summary>
    public string? Parent { get; set; }
    /// <summary>How many lines have it, which can be more than Lines shows.</summary>
    public int LineCount { get; set; }
    public List<ContentLineDto> Lines { get; set; } = [];
  }

  /// <param name="Text">Long lines are cut around the match.</param>
  public record ContentLineDto(int Line, string Text);

  public class ContentHitsDto {
    /// <summary>How many items have the text.</summary>
    public int Total { get; set; }
    /// <summary>Where the next page starts, or null when Items reaches the last match.</summary>
    public int? Next { get; set; }
    public string? Note { get; set; }
    public List<ContentHitDto> Items { get; set; } = [];
  }
}
