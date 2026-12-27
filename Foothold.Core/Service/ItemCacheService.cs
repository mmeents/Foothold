using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Foothold.Core.Entities;
using Foothold.Core.Extensions;
using Foothold.Core.Models;

namespace Foothold.Core.Service {

  public interface IItemCacheService {
    public Task<ItemDto?> GetItemAsync(int itemId, CancellationToken cancellationToken, bool? skipCache = null);
    public bool RemoveCacheItem(int itemId);
    public bool ClearCache();
  }


  public class ItemCacheService : IItemCacheService {
    private readonly IServiceScopeFactory _serviceScopeFactory;    
    private readonly ConcurrentDictionary<int, ItemDto> _itemCache;

    public ItemCacheService(IServiceScopeFactory serviceScopeFactory) {
      _serviceScopeFactory = serviceScopeFactory;     
      _itemCache = new ConcurrentDictionary<int, ItemDto>();
    }   

    public async Task<ItemDto?> GetItemAsync(int itemId, CancellationToken cancellationToken, bool? skipCache = null) {
      if (skipCache == true) {
        _itemCache.TryRemove(itemId, out _);
      }
      if (skipCache != true && _itemCache.TryGetValue(itemId, out var cachedItem)) {
        return cachedItem;
      }
      using (var scope = _serviceScopeFactory.CreateScope()) {
        var _context = scope.ServiceProvider.GetRequiredService<FootholdDb>();        
        var item = await _context.GetItemDtoById(itemId, cancellationToken);
        if (item != null) {        
          _itemCache.TryAdd(itemId, item);
          return item;
        }
        return null;
      }
    }

    public bool RemoveCacheItem(int itemId) {
      return _itemCache.TryRemove(itemId, out _);
    }

    public bool ClearCache() {
      _itemCache.Clear();
      return true;
    }

  }
}
