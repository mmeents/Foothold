namespace Foothold.Core.Models {

  /// <summary>What an edit did, with enough of the text around it that the agent needn't read it again.</summary>
  public class EditResultDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Of the text after the edit. Send it with the next one.</summary>
    public string ContentHash { get; set; } = string.Empty;
    /// <summary>The lines that hold the new text, or for a delete the line where the text was.</summary>
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public int TotalLines { get; set; }
    public string? Note { get; set; }
    /// <summary>First line of Content, which starts a little before StartLine.</summary>
    public int? ContentStartLine { get; set; }
    /// <summary>Null after a long edit, which the agent just sent and doesn't need back.</summary>
    public string? Content { get; set; }
  }
}
