using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Foothold.Tests.Service {

  [TestClass]
  public sealed class ItemTypeLookupTests {
    private static IItemTypeLookupComboProvider Lookup => TestHost.Services.GetRequiredService<IItemTypeLookupComboProvider>();

    [TestMethod]
    public async Task Group_ListsItsTypes() {
      var ids = await Ids((int)AItemType.TodoStatuses);
      CollectionAssert.Contains(ids, (int)AItemType.TodoNotStarted);
      CollectionAssert.DoesNotContain(ids, (int)AItemType.TodoStatuses);
    }

    /// <summary>A stored value that is missing from its list shows as (None), which looks like it was never set.</summary>
    [TestMethod]
    public async Task EveryLookupTheFirstSessionSet_IsInItsList() {
      var checkedCount = 0;
      foreach (var fresh in TestHost.FreshInstall) {
        foreach (var p in (await TestHost.Load(fresh.Id)).Properties) {
          if (p.EditorTypeId != (int)AEditorType.LookupType || !int.TryParse(p.Value, out var value) || value == 0) continue;
          CollectionAssert.Contains(await Ids(p.ReferenceItemTypeId), value, $"{fresh.Type}.{p.Name} is {value}.");
          checkedCount++;
        }
      }
      Assert.IsTrue(checkedCount > 0, "No lookups were set, so nothing was checked.");
    }

    /// <summary>A default with no type to look up gives an editor that can only ever say (None).</summary>
    [TestMethod]
    public void EveryLookupProperty_SaysWhatItLooksUp() {
      var missing = ItemPropertyDefaultsExt.DefaultProps
        .SelectMany(d => d.Value, (d, p) => (Type: d.Key, Property: p))
        .Where(x => x.Property.EditorTypeId is (int)AEditorType.LookupType or (int)AEditorType.CmdPicker
          && x.Property.ReferenceItemTypeId is null or 0)
        .Select(x => $"{x.Type}.{x.Property.Key}").ToList();
      Assert.AreEqual(0, missing.Count, string.Join(", ", missing));
    }

    private static async Task<List<int>> Ids(int? typeId) =>
      (await Lookup.GetValuesAsync(typeId)).Select(v => (int)v.Value).ToList();
  }
}
