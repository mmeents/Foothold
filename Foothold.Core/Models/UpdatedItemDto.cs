namespace Foothold.Core.Models {

  /// <summary>An item after a rename.</summary>
  public record RenamedItemDto(int Id, string Name, string? FilePath);

  /// <summary>A property after a change, with the value as it was stored.</summary>
  public record UpdatedPropertyDto(int ItemId, string Name, string Value, string? Note);
}
