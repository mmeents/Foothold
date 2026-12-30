using Foothold.Core.Entities;
using Foothold.Core.Service;

namespace Foothold.Core.Extensions {

  public static class ChangeLogExt {
    /// <summary>CommandId of a save made in the app itself. Not an ACmd, because agents can't be given it.</summary>
    public const int FromApp = 0;

    // Values of ChangeLog.Field. A property uses its own name.
    public const string Content = "Content";
    public const string Name = "Name";
    public const string FilePath = "FilePath";
    public const string ItemType = "ItemType";
    /// <summary>The item was dragged somewhere else. Both sides are the parent's id and name.</summary>
    public const string Parent = "Parent";
    /// <summary>The item is new. Always logged, so an empty file and a folder show up too.</summary>
    public const string Added = "Added";
    /// <summary>The item was removed in the app. Before has a deleted file's text.</summary>
    public const string Removed = "Removed";
    /// <summary>A gateway's model keys, one a line, before and after a sync.</summary>
    public const string Models = "Models";

    /// <summary>
    /// Adds a row when the value really changes. The caller saves it: together with the change when that is in the
    /// database too, or before the change when it is a file.
    /// </summary>
    /// <param name="commandId">An ACmd, or FromApp.</param>
    /// <param name="secret">Leaves out the texts and their hashes. A row with neither text is always a secret one.</param>
    public static void AddChange(this FootholdDb context, int itemId, int sessionId, int commandId, string field,
        string? before, string? after, bool secret = false) {

      if ((before ?? "") == (after ?? "") && field is not (Added or Removed)) return;
      context.ChangeLogs.Add(new ChangeLog {
        ItemId = itemId,
        SessionId = sessionId,
        CommandId = commandId,
        Field = field,
        Before = secret ? null : ChangeText.Pack(before),
        After = secret ? null : ChangeText.Pack(after),
        BeforeHash = secret || before == null ? null : ContentHash.Of(before),
        AfterHash = secret || after == null ? null : ContentHash.Of(after),
        CreatedUtc = DateTime.UtcNow
      });
    }
  }
}
