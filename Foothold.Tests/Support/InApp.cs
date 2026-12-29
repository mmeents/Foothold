using Foothold.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Support {

  /// <summary>What the owner does in the app, where an agent's tool would be refused.</summary>
  public static class InApp {

    /// <summary>Saves a property the way the Properties tab does, without what follows from it.</summary>
    public static Task Save(int itemId, string name, string value) => TestHost.Query(async db => {
      var property = await db.ItemProperties.AsNoTracking().SingleAsync(p => p.ItemId == itemId && p.Name == name);
      return await db.SavePropertyRow(property.Id, TestHost.Session.SessionId, ChangeLogExt.FromApp, value, property.ReferenceItemTypeId);
    });
  }
}
