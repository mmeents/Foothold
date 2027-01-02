using Foothold.Core;
using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Sessions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FootholdApp.Extensions {
  public static class AppExts {
    private static IServiceScopeFactory? _serviceScopeFactory;
    public static void Initialize(IServiceProvider root) =>
      _serviceScopeFactory = root.GetRequiredService<IServiceScopeFactory>();

    public static async Task<T> Send<T>(IRequest<T> request, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, ct);
    }

    public static async Task Send(IRequest request, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, ct);
    }

    public static async Task<AppSessionResponse?> GetAppSessionAsync(CancellationToken ct = default) {
      return await AppExts.Send(new GetAppSessionCommand(Cx.AppNameLocal), ct);
    }

    public static async Task<ItemDto?> GetItemById(int itemId, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory!.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var item = await context.GetItemDtoById(itemId, ct);
      return item;
    }

    public static async Task<string> GetItemPathAsync(int itemId, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      return await scope.ServiceProvider.GetRequiredService<FootholdDb>().GetItemPath(itemId, ct);
    }

    public static async Task<List<ItemDto>> GetItemsByIds(List<int> itemIds, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      if (itemIds == null || itemIds.Count == 0) return new List<ItemDto>();
      await using var scope = _serviceScopeFactory!.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var results = new List<ItemDto>();
      foreach (var batch in itemIds.Chunk(499)) {
        results.AddRange(await context.Items
          .AsNoTracking()
          .Where(i => batch.Contains(i.Id) && !i.IsArchived)
          .Select(ItemProjections.ToItemDto)
          .AsSplitQuery()
          .ToListAsync(ct));
      }
      return results;
    }

    public static async Task<Dictionary<int, ItemTypeDto>> GetAllTypes(CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory!.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();

      var itemTypes = await context.ItemTypes
        .AsNoTracking()
        .Where(r => r.Id >= (int)AItemType.OrganizationModel).ToListAsync(ct);

      return itemTypes.ToDictionary(it => it.Id, it => new ItemTypeDto {
        Id = it.Id,
        Name = it.Name,
        Description = it.Description
      });
    }

    /// <summary>For items that live in the database. Scanned files and folders go through SaveScannedItemAsync.</summary>
    public static async Task UpdateItemAsync(ItemDto item) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var session = scope.ServiceProvider.GetRequiredService<IAppSessionService>();
      var row = await context.SaveItemRow(item.Id, session.SessionId, ChangeLogExt.FromApp,
        item.Name, item.FilePath, item.ItemTypeId, item.Content);
      item.FilePath = row.FilePath;
      item.ContentHash = row.ContentHash;
      item.Modified = row.Modified;
    }

    /// <summary>Renames and/or rewrites the file on disk, then copies the new row values back to item.</summary>
    public static async Task SaveScannedItemAsync(ItemDto item, int machineId, string? text) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var session = scope.ServiceProvider.GetRequiredService<IAppSessionService>();
      var row = await context.SaveFileItem(item.Id, machineId, session.SessionId, item.Name, text);
      item.Name = row.Name;
      item.FilePath = row.FilePath;
      item.Extension = row.Extension;
      item.SizeInBytes = row.SizeInBytes;
      item.Created = row.Created;
      item.Modified = row.Modified;
      item.Indexed = row.Indexed;
    }

    public static async Task SavePropertyAsync(ItemPropertyDto property) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var session = scope.ServiceProvider.GetRequiredService<IAppSessionService>();
      var row = await context.SavePropertyRow(property.Id, session.SessionId, ChangeLogExt.FromApp,
        property.Value, property.ReferenceItemTypeId);
      property.ValueHash = row.ValueHash;
    }
  }
}
