using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Gateways;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Gateways {

  /// <summary>Turning gateways on and off, and keeping their models in step. Every test starts with all of them off.</summary>
  [TestClass]
  public sealed class GatewayTests {
    private static int GatewaysId => TestHost.FreshInstall.Single(i => i.Type == AItemType.GatewaysModel).Id;

    [TestInitialize]
    public async Task TurnAllOff() {
      foreach (var fake in new[] { FakeGateway.LmStudio, FakeGateway.Grok }) {
        fake.Keys = [];
        fake.Problem = null;
      }
      foreach (var kind in GatewayKind.All) await SaveInApp(GatewaysId, (kind.Switch, "False"));
    }

    [TestMethod]
    public async Task ClaudeSwitch_BringsBackTheSameModels() {
      Assert.IsNull(await SaveInApp(GatewaysId, (Cx.ItHasClaudePresence, "True")));
      var gateway = await Gateway(AItemType.PresenceClaudeGatewayModel);
      var models = await Models(gateway!.Value);
      Assert.IsTrue(models.Count > 0 && models.Keys.All(k => k.StartsWith("claude-")));

      await SaveInApp(GatewaysId, (Cx.ItHasClaudePresence, "False"));
      Assert.IsNull(await Gateway(AItemType.PresenceClaudeGatewayModel));
      Assert.AreEqual(0, (await Models(gateway.Value)).Count);

      await SaveInApp(GatewaysId, (Cx.ItHasClaudePresence, "True"));
      Assert.AreEqual(gateway, await Gateway(AItemType.PresenceClaudeGatewayModel));
      CollectionAssert.AreEquivalent(models, await Models(gateway.Value));
    }

    [TestMethod]
    public async Task ClaudeSync_KeepsWhatTheOwnerDid() {
      await SaveInApp(GatewaysId, (Cx.ItHasClaudePresence, "True"));
      var gateway = (await Gateway(AItemType.PresenceClaudeGatewayModel))!.Value;
      var unwanted = (await Models(gateway)).First();
      await TestHost.Send(new RemoveItemCommand(unwanted.Value));
      var own = await TestHost.Send(new AddChildItemCommand(gateway, AItemType.PresModelClaudeModel, "My own"));
      await SaveInApp(own.Id, (Cx.ItModelKey, "claude-own"));

      var result = await TestHost.Send(new SyncGatewayModelsCommand(gateway));
      Assert.AreEqual((0, 0, 0), (result.Added, result.Returned, result.Archived));
      var models = await Models(gateway);
      Assert.AreEqual(own.Id, models["claude-own"]);
      Assert.IsFalse(models.ContainsKey(unwanted.Key));
    }

    [TestMethod]
    public async Task LiveSync_FollowsTheGateway() {
      FakeGateway.LmStudio.Keys = ["a", "b"];
      await SaveInApp(GatewaysId, (Cx.ItHasLmStudioPresence, "True"));
      var gateway = (await Gateway(AItemType.PresenceLmStudioGatewayModel))!.Value;
      var first = await Models(gateway);
      CollectionAssert.AreEquivalent(new[] { "a", "b" }, first.Keys);
      var a = await TestHost.Load(first["a"]);
      Assert.AreEqual(("Name of a", "Name of a", "{}"), (a.Name, a.Prop(Cx.ItModelName), a.Prop(Cx.ItModelDetails)));

      await TestHost.Send(new UpdateItemNameCommand(first["a"], "My a"));      // matched by key, so this may change
      FakeGateway.LmStudio.Keys = ["a", "c", "c"];
      var result = await TestHost.Send(new SyncGatewayModelsCommand(gateway));
      Assert.AreEqual(new GatewaySyncResult(1, 0, 1, 2), result);
      Assert.AreEqual("My a", (await TestHost.Load(first["a"])).Name);
      var log = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().OrderBy(c => c.Id).LastAsync(c => c.ItemId == gateway));
      Assert.AreEqual((ChangeLogExt.Models, "a\nb", "a\nc"), (log.Field, ChangeText.Unpack(log.Before), ChangeText.Unpack(log.After)));

      FakeGateway.LmStudio.Keys = ["a", "b"];
      Assert.AreEqual(new GatewaySyncResult(0, 1, 1, 2), await TestHost.Send(new SyncGatewayModelsCommand(gateway)));
      Assert.AreEqual(first["b"], (await Models(gateway))["b"]);
    }

    [TestMethod]
    public async Task Problem_IsToldAndLosesNothing() {
      FakeGateway.Grok.Keys = ["g"];
      await SaveInApp(GatewaysId, (Cx.ItHasGrokPresence, "True"));
      var gateway = (await Gateway(AItemType.PresenceGrokGatewayModel))!.Value;

      FakeGateway.Grok.Problem = "Not logged in.";
      StringAssert.Contains(await SaveInApp(gateway, (Cx.ItReSync, "True")), "Not logged in.");
      Assert.IsFalse((await TestHost.Load(gateway)).Prop(Cx.ItReSync).AsBoolean());
      Assert.AreEqual(1, (await Models(gateway)).Count);

      FakeGateway.Grok.Problem = null;
      FakeGateway.Grok.Keys = ["g", "h"];
      Assert.IsNull(await SaveInApp(gateway, (Cx.ItReSync, "True")));
      Assert.AreEqual(2, (await Models(gateway)).Count);
    }

    [TestMethod]
    public async Task Agent_CanTurnOnButNotOffOrRedirectTheToken() {
      FakeGateway.LmStudio.Problem = "No address.";
      var result = await SaveAsAgent(GatewaysId, Cx.ItHasLmStudioPresence, "true");
      StringAssert.Contains(result.Note, "No address.");
      var gateway = (await Gateway(AItemType.PresenceLmStudioGatewayModel))!.Value;
      await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsAgent(GatewaysId, Cx.ItHasLmStudioPresence, "false"));
      Assert.AreEqual(gateway, await Gateway(AItemType.PresenceLmStudioGatewayModel));

      await SaveInApp(gateway, (Cx.ItApiToken, ""));
      await SaveAsAgent(gateway, Cx.ItUrlBase, "http://localhost:1234");
      await SaveInApp(gateway, (Cx.ItApiToken, "encrypted"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsAgent(gateway, Cx.ItUrlBase, "http://elsewhere:1234"));
      await SaveInApp(gateway, (Cx.ItApiToken, ""));
    }

    [TestMethod]
    public async Task Gateway_IsOnlyRemovedByItsSwitch() {
      await SaveInApp(GatewaysId, (Cx.ItHasClaudePresence, "True"));
      var gateway = (await Gateway(AItemType.PresenceClaudeGatewayModel))!.Value;
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new RemoveItemCommand(gateway)));
    }

    // What the Properties tab does.
    private static async Task<string?> SaveInApp(int itemId, params (string Name, string Value)[] values) {
      foreach (var (name, value) in values) {
        await TestHost.Query(async db => {
          var id = await db.ItemProperties.Where(p => p.ItemId == itemId && p.Name == name).Select(p => p.Id).SingleAsync();
          return await db.SavePropertyRow(id, TestHost.Session.SessionId, ChangeLogExt.FromApp, value, null);
        });
      }
      return await TestHost.Send(new AfterPropertySaveCommand(itemId, values.Select(v => v.Name).ToList()));
    }

    private static Task<UpdatedPropertyDto> SaveAsAgent(int itemId, string name, string value) =>
      TestHost.Send(new UpdateItemPropertyCommand(itemId, name, value));

    private static Task<int?> Gateway(AItemType type) => TestHost.Query(db => db.Items
      .Where(i => i.ParentId == GatewaysId && i.ItemTypeId == (int)type && !i.IsArchived)
      .Select(i => (int?)i.Id).SingleOrDefaultAsync());

    /// <summary>The ids of a gateway's models by their keys.</summary>
    private static Task<Dictionary<string, int>> Models(int gatewayId) => TestHost.Query(db => db.ItemProperties
      .Where(p => p.Item.ParentId == gatewayId && !p.Item.IsArchived && p.Name == Cx.ItModelKey)
      .ToDictionaryAsync(p => p.Value ?? "", p => p.ItemId));
  }
}
