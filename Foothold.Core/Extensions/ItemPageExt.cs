using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Extensions {
  public static class ItemPageExt {
    private const int Reserve = 2000;             // room for the tool's envelope, and later its notes
    private const int MaxNodes = 200;
    private const int PropertyPreview = 1000;     // characters of a value shown in the property list

    /// <summary>
    /// One item with its properties, a window of its content and a window of its children, sized to fit an MCP
    /// response. A file's content is read from disk, if FileGuard allows it.
    /// </summary>
    /// <param name="machineId">The machine this runs on. Files that belong to another one can't be read.</param>
    public static async Task<ItemPageDto?> GetItemPage(this FootholdDb context, int itemId, int machineId,
        int startLine = 1, int startNode = 1, string? property = null, CancellationToken cancellationToken = default) {

      startLine = Math.Max(startLine, 1);
      startNode = Math.Max(startNode, 1);

      var page = await context.Items.AsNoTracking()
        .Where(i => i.Id == itemId && !i.IsArchived)
        .Select(i => new ItemPageDto {
          Id = i.Id,
          ParentId = i.ParentId,
          Name = i.Name,
          TypeId = i.ItemTypeId,
          Type = i.ItemType.Name,
          MachineId = i.MachineId,
          MachineName = i.Machine == null ? null : i.Machine.Name,
          FilePath = i.FilePath,
          SizeInBytes = i.SizeInBytes,
          Modified = i.Modified,
          Content = i.Content,
          TotalNodes = i.Children.Count(c => !c.IsArchived)
        })
        .FirstOrDefaultAsync(cancellationToken);
      if (page == null) return null;
      if (page.Modified is { } modified) page.Modified = DateTime.SpecifyKind(modified, DateTimeKind.Utc);   // SQL drops the kind

      var stored = page.Content;
      page.Content = null;
      var budget = new PageBudget(Cx.resultMcpMaxCharLength - Reserve);
      budget.TryTake(page);

      if (!string.IsNullOrWhiteSpace(property)) {
        var (value, problem) = await context.ReadProperty(itemId, property, cancellationToken);
        page.ContentNote = problem;
        page.TakeContent(value, startLine, budget);
        return page;
      }

      // A continuation page carries only the part it continues.
      var wantsLines = startLine > 1 || startNode == 1;
      var wantsNodes = startNode > 1 || startLine == 1;

      if (wantsLines && page.TypeId == (int)AItemType.RelativeFileModel) {
        (stored, page.ContentNote) = await context.ReadFile(page, machineId, cancellationToken);
      }
      var hasLines = wantsLines && !string.IsNullOrEmpty(stored);
      if (wantsLines && stored != null && page.ContentNote == null) page.ContentHash = ContentHash.Of(stored);

      if (startLine == 1 && startNode == 1) await context.TakeProperties(page, budget, cancellationToken);
      if (wantsNodes) {
        await context.TakeNodes(page, startNode, budget, hasLines ? budget.Left * 2 / 3 : 0, cancellationToken);
      }
      if (hasLines) page.TakeContent(stored, startLine, budget);
      return page;
    }

    private static void TakeContent(this ItemPageDto page, string? text, int startLine, PageBudget budget) {
      if (string.IsNullOrEmpty(text)) return;
      var lines = PageBudget.SplitLines(text);
      page.TotalLines = lines.Count;
      if (startLine > lines.Count) {
        page.ContentNote = $"There are only {lines.Count} lines.";
        return;
      }

      var (window, endLine, isCut) = budget.TakeLines(lines, startLine, Cx.resultMcpMaxLines);
      page.Content = window;
      page.StartLine = startLine;
      page.EndLine = endLine;
      if (endLine < lines.Count) page.NextLine = endLine + 1;
      if (isCut) page.ContentNote = $"Line {startLine} has {lines[startLine - 1].Length} characters; only the first {window.Length} are shown.";
    }

    private static async Task TakeProperties(
        this FootholdDb context, ItemPageDto page, PageBudget budget, CancellationToken cancellationToken) {

      var properties = await context.ReadableProperties(page.Id).ToListAsync(cancellationToken);
      var reserve = budget.Left * 2 / 3;
      foreach (var p in properties) {
        if (p.Value?.Length > PropertyPreview) {
          p.Value = PageBudget.Cut(p.Value, PropertyPreview);
          p.IsCut = true;
        }
        if (!budget.TryTake(p, reserve)) {
          p.IsCut = p.Value != null;                // still listed, so the agent knows to ask for it
          p.Value = null;
          budget.TryTake(p);
        }
        page.Properties.Add(p);
      }
    }

    private static async Task TakeNodes(this FootholdDb context, ItemPageDto page, int startNode,
        PageBudget budget, int reserve, CancellationToken cancellationToken) {

      var nodes = await context.Items.AsNoTracking()
        .Where(i => i.ParentId == page.Id && !i.IsArchived)
        .OrderBy(i => i.Rank).ThenBy(i => i.Id)
        .Skip(startNode - 1).Take(MaxNodes)
        .Select(i => new ItemPageNodeDto {
          Id = i.Id,
          Name = i.Name,
          TypeId = i.ItemTypeId,
          Type = i.ItemType.Name,
          SizeInBytes = i.SizeInBytes,
          NodeCount = i.Children.Count(c => !c.IsArchived)
        })
        .ToListAsync(cancellationToken);

      page.Nodes = nodes.TakeWhile(n => budget.TryTake(n, reserve)).ToList();
      var next = startNode + page.Nodes.Count;
      if (page.Nodes.Count > 0 && next <= page.TotalNodes) page.NextNode = next;
    }

    /// <summary>
    /// Secret values are left out in the SQL, so they never reach this process or MediatorLogs. The type's
    /// default is checked too, because AddUpdateItemPropertyCommand can change a property's own editor.
    /// </summary>
    private static IQueryable<ItemPagePropertyDto> ReadableProperties(this FootholdDb context, int itemId) {
      const int password = (int)AEditorType.Password;
      return context.ItemProperties.AsNoTracking()
        .Where(p => p.ItemId == itemId)
        .OrderBy(p => p.Rank).ThenBy(p => p.Id)
        .Select(p => new ItemPagePropertyDto {
          Id = p.Id,
          Name = p.Name,
          IsSecret = p.EditorTypeId == password
            || (p.ItemPropertyDefault != null && p.ItemPropertyDefault.EditorTypeId == password),
          HasValue = p.Value != null && p.Value != "",
          Value = p.EditorTypeId == password
            || (p.ItemPropertyDefault != null && p.ItemPropertyDefault.EditorTypeId == password) ? null : p.Value
        });
    }

    private static async Task<(string? Value, string? Problem)> ReadProperty(
        this FootholdDb context, int itemId, string name, CancellationToken cancellationToken) {

      var properties = await context.ReadableProperties(itemId).ToListAsync(cancellationToken);
      var found = properties.FirstOrDefault(p => p.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
      if (found == null) return (null, $"There is no property named '{name}'.");
      if (found.IsSecret) return (null, $"'{found.Name}' is a secret and can't be read.");
      return (found.Value, null);
    }

    private static async Task<(string? Text, string? Problem)> ReadFile(
        this FootholdDb context, ItemPageDto file, int machineId, CancellationToken cancellationToken) {
      var blocked = await context.WhyFileBlocked(file, machineId, cancellationToken);
      if (blocked != null) return (null, blocked);
      if (file.FilePath!.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && await context.ReadPdfText(file.Id, cancellationToken) is { } text)
        return (text, "This is the text of its pages. To change it, edit the page items named in it.");
      return await TextFileReader.ReadAsync(file.FilePath!, cancellationToken);
    }

    /// <summary>What was read from a pdf, in one piece. Null when its pages are not in the tree.</summary>
    public static async Task<string?> ReadPdfText(this FootholdDb context, int fileId, CancellationToken cancellationToken) {
      var pages = await context.Items.AsNoTracking()
        .Where(i => i.ItemTypeId == (int)AItemType.PdfPageModel && !i.IsArchived && i.Parent!.ParentId == fileId && !i.Parent.IsArchived)
        .OrderBy(i => i.Rank).ThenBy(i => i.Id)
        .Select(i => new { i.Id, i.Name, i.Content })
        .ToListAsync(cancellationToken);
      return pages.Count == 0 ? null : string.Join("\n", pages.Select(p => $"<!-- {p.Name}, item {p.Id} -->\n{p.Content}"));
    }

    /// <summary>Null when an agent may read and edit the file, otherwise the reason it may not.</summary>
    internal static async Task<string?> WhyFileBlocked(
        this FootholdDb context, ItemPageDto file, int machineId, CancellationToken cancellationToken) {

      if (file.MachineId == null || file.MachineId != machineId) {
        return $"The file is on machine {file.MachineName ?? "(not set)"}, so it can't be reached from here.";
      }
      if (string.IsNullOrWhiteSpace(file.FilePath)) return "The item has no file path.";

      var roots = await context.Items.AsNoTracking()
        .Where(i => i.MachineId == machineId && !i.IsArchived && i.FilePath != null
          && i.ItemTypeId == (int)AItemType.ProjectFolderModel)
        .Select(i => i.FilePath!)
        .ToListAsync(cancellationToken);
      return FileGuard.WhyBlocked(file.FilePath, roots);
    }
  }
}
