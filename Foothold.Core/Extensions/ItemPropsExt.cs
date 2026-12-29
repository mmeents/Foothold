using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Models;
using MediatR;
using System.Security.Cryptography;
using System.Text;

namespace Foothold.Core.Extensions {
  public static class ItemPropsExt {
    
    public static long? ComputeHash(this string? value) {
      if (value is null) return null;
      var bytes = SHA256.HashData(Encoding.Unicode.GetBytes(value));
      return BitConverter.ToInt64(bytes, 0);
    }

    public static string AsIntString(this AItemType item) {
      int itemValue = (int)item;
      return itemValue.ToString();
    }

    public static string Prop(this Item item, string name) =>
      item.Properties.FirstOrDefault(p => p.Name == name)?.Value ?? "";

    public static int PropInt(this Item item, string name) =>
      int.TryParse(item.Prop(name), out var v) ? v : 0;

    /// <summary>Sets a property of a loaded row. Does nothing when it doesn't have it. The caller saves, and logs it if it should be.</summary>
    internal static void SetProp(this Item row, string name, string value) {
      if (row.Properties.FirstOrDefault(p => p.Name == name) is not { } property) return;
      property.Value = value;
      property.ValueHash = value.ComputeHash();
    }

    public static List<int> RelIds(this Item item) =>
      item.Children
        .Where(r => r.Id != 0)
        .OrderBy(r => r.Rank)
        .Select(r => r.Id).ToList();

    public static List<int> RelIds(this Item item, AItemType type) =>
      item.Children
        .Where(r => r.ItemTypeId == (int)type && r.Id != 0)
        .OrderBy(r => r.Rank)
        .Select(r => r.Id).ToList();

    public static string Prop(this ItemDto item, string name) =>
      item.Properties.FirstOrDefault(p => p.Name == name)?.Value ?? "";

    public static int PropInt(this ItemDto item, string name) =>
      int.TryParse(item.Prop(name), out var v) ? v : 0;
  }

  public static class Hx {
    public static int StableId(int itemTypeId, string key) {
      var bytes = System.Text.Encoding.UTF8.GetBytes($"{itemTypeId}|{key}");
      var hash = System.Security.Cryptography.SHA256.HashData(bytes);
      return (int)(BitConverter.ToUInt32(hash, 0) & 0x7FFFFFFF);
    }
  }

}
