namespace Foothold.Core.Models {

  /// <summary>
  /// One item, cut to fit a single MCP response. NextLine and NextNode say where to continue; null means
  /// that part was read to its end or was not asked for on this page.
  /// </summary>
  public class ItemPageDto {
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int? MachineId { get; set; }
    public string? MachineName { get; set; }
    public string? FilePath { get; set; }
    public long? SizeInBytes { get; set; }
    public DateTime? Modified { get; set; }

    /// <summary>First page only.</summary>
    public List<ItemPagePropertyDto> Properties { get; set; } = [];

    /// <summary>Lines StartLine to EndLine, joined with \n whatever the file uses.</summary>
    public string? Content { get; set; }
    /// <summary>Why Content is missing or incomplete.</summary>
    public string? ContentNote { get; set; }
    /// <summary>Of the whole text, not just this page, so it is the same on every page until someone edits it.</summary>
    public string? ContentHash { get; set; }
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public int TotalLines { get; set; }
    public int? NextLine { get; set; }

    public List<ItemPageNodeDto> Nodes { get; set; } = [];
    public int TotalNodes { get; set; }
    public int? NextNode { get; set; }
  }

  public class ItemPagePropertyDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
    /// <summary>Value was shortened. Ask for the property by name to read all of it.</summary>
    public bool IsCut { get; set; }
    /// <summary>A password or token. Value is always null; HasValue says whether one is set.</summary>
    public bool IsSecret { get; set; }
    public bool HasValue { get; set; }
  }

  public class ItemPageNodeDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public long? SizeInBytes { get; set; }
    public int NodeCount { get; set; }
  }
}
