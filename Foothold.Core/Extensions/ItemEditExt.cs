using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {

  /// <param name="Text">All of the new text.</param>
  /// <param name="Start">Where the changed part begins in it.</param>
  /// <param name="Length">How long the changed part is, 0 when text was only removed.</param>
  public record TextEdit(string Text, int Start, int Length, string? Note = null);

  /// <summary>The one way agents change content, so every edit tool gets the same checks and is logged.</summary>
  public static class ItemEditExt {
    private const int LinesAround = 2;
    private const int PreviewLines = 40;
    private const int PreviewChars = 4000;

    /// <summary>
    /// Changes an item's content: a file on disk, or for every other type the text in its row.
    /// A file's row is left alone: the scan that follows updates it, and that is what makes the app show the change.
    /// For the rest the app sees the ChangeLog row.
    /// </summary>
    /// <param name="cmd">The tool that asked for it, for the ChangeLog.</param>
    /// <param name="expectedHash">ContentHash from the agent's last read. Empty skips the check, unless mustHaveRead.</param>
    /// <param name="mustHaveRead">For edits that would destroy the wrong text if the agent is out of date.</param>
    /// <param name="edit">Gets the text with \n line endings. Throws to refuse, and then nothing is written.</param>
    public static async Task<EditResultDto> EditContent(this FootholdDb context, int itemId, IAppSessionService session, ACmd cmd,
        string? expectedHash, bool mustHaveRead, Func<string, TextEdit> edit, CancellationToken cancellationToken = default) {

      var item = await context.Items.AsNoTracking()
        .Where(i => i.Id == itemId && !i.IsArchived)
        .Select(i => new ItemPageDto {
          Id = i.Id,
          Name = i.Name,
          TypeId = i.ItemTypeId,
          Type = i.ItemType.Name,
          MachineId = i.MachineId,
          MachineName = i.Machine == null ? null : i.Machine.Name,
          FilePath = i.FilePath
        })
        .FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"Item {itemId} was not found.");

      TextEdit? done = null;
      string Change(string old) {
        CheckHash(old, expectedHash, mustHaveRead);
        done = edit(old);
        return done.Text;
      }
      if (item.TypeId == (int)AItemType.RelativeFileModel) {
        await context.EditFile(item, session, cmd, Change, cancellationToken);
      } else {
        await context.EditRow(item.Id, session, cmd, Change, cancellationToken);
      }
      return Describe(item, done!);
    }

    // The ChangeLog row is saved first, so no edit can go unlogged. If the write itself then fails, that row stays:
    // after half a write it holds the only copy of the old text.
    private static async Task EditFile(this FootholdDb context, ItemPageDto item, IAppSessionService session, ACmd cmd,
        Func<string, string> edit, CancellationToken cancellationToken) {

      var blocked = await context.WhyFileBlocked(item, session.MachineId, cancellationToken);
      if (blocked != null) throw new InvalidOperationException(blocked);

      await TextFileWriter.EditAsync(item.FilePath!, edit, async (before, after) => {
        context.AddChange(item.Id, session.SessionId, (int)cmd, ChangeLogExt.Content, before, after);
        await context.SaveChangesAsync(cancellationToken);
      }, cancellationToken);
    }

    // UPDLOCK does what the open file does above: a second editor waits here, and then reads the first one's text.
    private static async Task EditRow(this FootholdDb context, int itemId, IAppSessionService session, ACmd cmd,
        Func<string, string> edit, CancellationToken cancellationToken) {

      await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
      var row = await context.Items
        .FromSql($"SELECT * FROM Items WITH (UPDLOCK) WHERE Id = {itemId}")
        .SingleAsync(cancellationToken);
      var old = row.Content ?? "";
      var text = TextFileWriter.Edit(old, edit);
      if (text == old) return;
      await context.SaveItemRow(row.Id, session.SessionId, (int)cmd, row.Name, row.FilePath, row.ItemTypeId, text, cancellationToken);
      await transaction.CommitAsync(cancellationToken);
    }

    private static void CheckHash(string text, string? expected, bool mustHaveRead) {
      if (string.IsNullOrWhiteSpace(expected)) {
        if (mustHaveRead && text.Length > 0)
          throw new InvalidOperationException("expectedHash is needed for this edit: the ContentHash that getItem or your last edit returned.");
        return;
      }
      if (!expected.Trim().Equals(ContentHash.Of(text), StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("The content changed since you read it. Read it again with getItem and redo the edit.");
    }

    private static EditResultDto Describe(ItemPageDto item, TextEdit edit) {
      var lines = PageBudget.SplitLines(edit.Text);
      var start = LineAt(edit.Text, edit.Start);
      var end = LineAt(edit.Text, edit.Start + Math.Max(edit.Length - 1, 0));   // - 1: a final \n belongs to its own line
      var from = Math.Max(start - LinesAround, 1);
      var count = Math.Min(end + LinesAround, lines.Count) - from + 1;
      var hasPreview = count is > 0 and <= PreviewLines;
      return new EditResultDto {
        Id = item.Id,
        Name = item.Name,
        ContentHash = ContentHash.Of(edit.Text),
        StartLine = start,
        EndLine = end,
        TotalLines = lines.Count,
        Note = edit.Note,
        ContentStartLine = hasPreview ? from : null,
        Content = hasPreview ? new PageBudget(PreviewChars).TakeLines(lines, from, count).Text : null
      };
    }

    private static int LineAt(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;
  }
}
