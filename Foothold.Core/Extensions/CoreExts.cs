using Foothold.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Foothold.Core.Extensions {
  public static class CoreExts {

    private static IServiceScopeFactory _serviceScopeFactory;

    public static void Initialize(IServiceProvider root) => _serviceScopeFactory = root.GetRequiredService<IServiceScopeFactory>();

    public static async Task<ItemDto?> GetItemById(int itemId, CancellationToken ct = default) {
      if (_serviceScopeFactory is null) throw new InvalidOperationException("Call Initialize first.");
      await using var scope = _serviceScopeFactory!.CreateAsyncScope();
      var context = scope.ServiceProvider.GetRequiredService<FootholdDb>();
      var item = await context.GetItemDtoById(itemId, ct);
      return item;
    }

  }
}
