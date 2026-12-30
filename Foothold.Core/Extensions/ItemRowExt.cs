using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Foothold.Core.Extensions {

  /// <summary>Saves what lives in the database, each change and its ChangeLog row in one transaction.</summary>
  public static class ItemRowExt {

    /// <summary>
    /// For items without a file of their own. Scanned files and folders go through SaveFileItem.
    /// A new name takes the path along, unless that was changed too, and a new path takes along the paths below it.
    /// Only the item itself is logged: its FilePath row says what happened to the rest.
    /// </summary>
    public static async Task<Item> SaveItemRow(this FootholdDb context, int itemId, int sessionId, int commandId,
        string name, string? filePath, int itemTypeId, string? content, CancellationToken cancellationToken = default) {

      var row = await context.Items.FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken)
        ?? throw new InvalidOperationException($"Item with id {itemId} not found");

      if (name != row.Name) {
        if (string.IsNullOrWhiteSpace(name) || name.Length > Cx.NameFieldMaxLength)
          throw new ArgumentException($"A name needs 1 to {Cx.NameFieldMaxLength} characters.");
        if (row.ItemTypeId == (int)AItemType.MachineModel)
          throw new InvalidOperationException("A machine can't be renamed: Foothold finds it by this name when it starts.");
        if ((filePath ?? "") == (row.FilePath ?? "")) filePath = row.PathAfterRename(name);
      }
      if (filePath != row.FilePath && !string.IsNullOrWhiteSpace(filePath) && !string.IsNullOrWhiteSpace(row.FilePath)
          && row.ItemTypeId != (int)AItemType.ProjectFolderModel)
        await context.MovePathsBelow(itemId, row.FilePath, filePath, cancellationToken);

      void Log(string field, string? before, string? after) =>
        context.AddChange(itemId, sessionId, commandId, field, before, after);
      Log(ChangeLogExt.Name, row.Name, name);
      Log(ChangeLogExt.FilePath, row.FilePath, filePath);
      Log(ChangeLogExt.ItemType, row.ItemTypeId.ToString(), itemTypeId.ToString());
      Log(ChangeLogExt.Content, row.Content, content);

      row.Name = name;
      row.FilePath = filePath;
      row.ItemTypeId = itemTypeId;
      row.Content = content;
      row.ContentHash = string.IsNullOrWhiteSpace(content) ? null :
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..16];
      row.Modified = DateTime.UtcNow;
      await context.SaveChangesAsync(cancellationToken);
      return row;
    }

    /// <summary>Archives everything below these items, but not the items themselves. The caller saves. Returns how many.</summary>
    internal static async Task<int> ArchiveBelow(this FootholdDb context, List<int> itemIds, CancellationToken cancellationToken) {
      var count = 0;
      var parents = itemIds;
      while (parents.Count > 0) {
        var next = new List<int>();
        foreach (var part in parents.Chunk(500)) {             // a log desk can hold more than one query takes
          var ids = part.ToList();
          var children = await context.Items
            .Where(i => i.ParentId != null && ids.Contains(i.ParentId.Value) && !i.IsArchived)
            .ToListAsync(cancellationToken);
          foreach (var child in children) child.IsArchived = true;
          next.AddRange(children.Select(c => c.Id));
        }
        count += next.Count;
        parents = next;
      }
      return count;
    }

    /// <summary>A password's change is logged without its values.</summary>
    /// <param name="value">For a password this is the encrypted text.</param>
    public static async Task<ItemProperty> SavePropertyRow(this FootholdDb context, int propertyId, int sessionId, int commandId,
        string? value, int? referenceItemTypeId, CancellationToken cancellationToken = default) {

      var row = await context.ItemProperties.FirstOrDefaultAsync(p => p.Id == propertyId, cancellationToken)
        ?? throw new InvalidOperationException($"Property {propertyId} not found");

      // The type's default counts too, because a property's own editor can be changed.
      const int password = (int)AEditorType.Password;
      var secret = row.EditorTypeId == password || await context.ItemPropertyDefaults
        .AnyAsync(d => d.Id == row.ItemPropertyDefaultId && d.EditorTypeId == password, cancellationToken);

      context.AddChange(row.ItemId, sessionId, commandId, row.Name, row.Value, value, secret);
      row.Value = value;
      row.ValueHash = value.ComputeHash();
      row.ReferenceItemTypeId = referenceItemTypeId;   // the reference editor can change this
      await context.SaveChangesAsync(cancellationToken);
      return row;
    }
  }
}
