using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Sessions;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests {

  /// <summary>What the first session builds on an empty database, and that later sessions do not build it again.</summary>
  [TestClass]
  public sealed class FreshInstallTests {

    // Types only: the names carry this machine's and user's names.
    private static readonly string[] ExpectedTree = [
      "OrganizationModel",
      "  MachineModel",
      "    GatewaysModel",
      "      PresenceAppUiGatewayModel",
      "        PresModelHumanModel",
      "    CredentialStoreModel",
      "    TeamModel",
      "      TeamMemberModel",
      "    DeskRolesModel",
      "    WorkGroupModel",
      "      DeskLogModel",
      "    ProjectFolderModel",
    ];

    // Created under the machine while ParentType() still says the org.
    // Fixing one changes the seed data, so it needs a migration. Remove it from this list when you do.
    private static readonly AItemType[] KnownMisplaced = [
//      AItemType.TeamModel,
//      AItemType.DeskRolesModel,
    ];

    [TestMethod]
    public void FirstSession_BuildsTheTree() {
      var actual = TestHost.FreshInstall.Select(i => new string(' ', i.Depth * 2) + i.Type);
      Assert.AreEqual(string.Join(Environment.NewLine, ExpectedTree), string.Join(Environment.NewLine, actual));

      // The tree is walked from the org, so a higher count means something was created but never attached.
      Assert.AreEqual(ExpectedTree.Length, TestHost.FreshInstallItemCount, "Items exist outside the org tree.");
    }

    /// <summary>The watcher finds project folders by MachineId, so one without it is silently never scanned.</summary>
    [TestMethod]
    public void EverythingUnderTheMachine_CarriesItsId() {
      var wrong = TestHost.FreshInstall
        .Where(i => i.Depth >= 2 && i.MachineId != TestHost.Session.MachineId)
        .Select(i => $"{i.Type} has {i.MachineId?.ToString() ?? "null"}").ToList();
      Assert.AreEqual(0, wrong.Count, string.Join(", ", wrong));
    }

    [TestMethod]
    public void EveryItem_SitsUnderItsDeclaredParentType() {
      var misplaced = TestHost.FreshInstall.Where(i => i.Type.ParentType() != i.ParentType).Select(i => i.Type).ToList();

      var added = misplaced.Except(KnownMisplaced).ToList();
      Assert.AreEqual(0, added.Count, "Parent does not match ParentType(): " + string.Join(", ", added));

      var done = KnownMisplaced.Except(misplaced).ToList();
      Assert.AreEqual(0, done.Count, "Now fixed, remove from KnownMisplaced: " + string.Join(", ", done));
    }

    /// <summary>Everything under a project folder is scanned and readable by agents, so nothing else may live there.</summary>
    [TestMethod]
    public async Task OnlyTheProjectFolder_IsAtProjects() {
      var projects = AppPathExt.AppProjectsPath;
      foreach (var fresh in TestHost.FreshInstall) {
        var path = (await TestHost.Load(fresh.Id)).FilePath;
        if (fresh.Type == AItemType.ProjectFolderModel) {
          Assert.AreEqual(projects, path);
        } else if (path != null) {
          Assert.IsFalse(path == projects || ScanFilter.IsUnder(path, projects), $"{fresh.Type} is at {path}");
        }
      }
      Assert.IsFalse(ScanFilter.IsUnder(AppPathExt.LogsAppPath, projects));
      Assert.IsFalse(ScanFilter.IsUnder(AppPathExt.KeysAppPath, projects));
    }

    [TestMethod]
    public async Task FirstSession_PointsTheUserAtTheirPresence() {
      var presence = TestHost.FreshInstall.Single(i => i.Type == AItemType.PresModelHumanModel);
      var member = TestHost.FreshInstall.Single(i => i.Type == AItemType.TeamMemberModel);
      Assert.AreEqual(presence.Id.ToString(), await Prop(member.Id, Cx.ItPresence));
    }

    [TestMethod]
    public async Task FirstSession_GivesTheStopDeskItsOperator() {
      var desk = TestHost.FreshInstall.Single(i => i.Type == AItemType.DeskLogModel);
      var member = TestHost.FreshInstall.Single(i => i.Type == AItemType.TeamMemberModel);
      Assert.AreEqual(member.Id.ToString(), await Prop(desk.Id, Cx.ItOperator));
    }

    [TestMethod]
    public async Task LaterSession_ReusesEverything() {
      var orgId = TestHost.Session.OrganizationId;
      var machineId = TestHost.Session.MachineId;
      var sessionId = TestHost.Session.SessionId;
      var itemsBefore = await TestHost.Query(db => db.Items.CountAsync());

      var again = await TestHost.Send(new GetAppSessionCommand(TestHost.Provider));

      Assert.IsNotNull(again);
      Assert.AreEqual(orgId, again.OrgId);
      Assert.AreEqual(machineId, again.MachineId);
      Assert.AreEqual(sessionId, again.SessionId, "Same machine, user and provider should share a session.");
      Assert.AreEqual(itemsBefore, await TestHost.Query(db => db.Items.CountAsync()));
    }

    private static async Task<string?> Prop(int itemId, string name) =>
      (await TestHost.Load(itemId)).Properties.Single(p => p.Name == name).Value;
  }
}
