using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Management;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Handlers.Todos;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Management {

  [TestClass]
  public sealed class ManagementTests {

    [TestMethod]
    public async Task WorkGroupsAndDesks_GoInAWorkGroup() {
      var group = await TestHost.Send(new AddWorkGroupCommand(Installed(AItemType.WorkGroupModel), "Editors"));
      var desk = await TestHost.Load((await TestHost.Send(new AddDeskCommand(group.Id, " Line  editor "))).Id);
      Assert.AreEqual(("Line editor", (int?)group.Id, (int)AItemType.DeskModel, (int?)TestHost.Session.MachineId),
        (desk.Name, desk.ParentId, desk.ItemTypeId, desk.MachineId));
      StringAssert.EndsWith(desk.FilePath, Path.Combine("Editors", "Line editor"));
      Assert.IsFalse(desk.Prop(Cx.ItEnabled).AsBoolean());
      Assert.AreEqual(0, desk.PropInt(Cx.ItDeskRole));
      Assert.AreEqual(1, await TestHost.Query(db => db.ChangeLogs.CountAsync(c => c.ItemId == desk.Id && c.Field == ChangeLogExt.Added)));
    }

    /// <summary>It has no path there, and a scan of the folder leaves it alone.</summary>
    [TestMethod]
    public async Task WorkGroup_CanBeKeptInAProject() {
      using var project = await TempProject.Create();
      await project.Add("docs/a.txt", "a");
      var folder = await project.IdOf("docs");
      var group = await TestHost.Send(new AddWorkGroupCommand(folder!, "Crew"));
      var desk = await TestHost.Send(new AddDeskCommand(group.Id, "Desk"));
      await TestHost.Send(new ScanProjectFolderCommand(project.ProjectId));
      var row = await TestHost.Load(group.Id);
      Assert.AreEqual(((int?)folder, (string?)null), (row.ParentId, row.FilePath));
      Assert.IsNull((await TestHost.Load(desk.Id)).FilePath);
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddDeskCommand(folder!, "Loose")));
    }

    [TestMethod]
    public async Task NewRole_HasNoTools() {
      var role = await TestHost.Load((await TestHost.Send(new AddDeskRoleCommand(Installed(AItemType.DeskRolesModel), "Editor"))).Id);
      Assert.AreEqual(((int)AItemType.DeskRoleModel, ""), (role.ItemTypeId, role.Prop(Cx.ItRoleCommands)));
    }

    /// <summary>A team that was added can be archived. The machine's own one can't, since nothing would bring it back.</summary>
    [TestMethod]
    public async Task Teams_GoInATeamAndHoldMembers() {
      var team = await TestHost.Send(new AddTeamCommand(Installed(AItemType.TeamModel), "Reviewers"));
      var member = await TestHost.Load((await TestHost.Send(new AddTeamMemberCommand(team.Id, "Rita"))).Id);
      Assert.AreEqual(((int?)team.Id, (int)AItemType.TeamMemberModel), (member.ParentId, member.ItemTypeId));
      StringAssert.EndsWith(member.FilePath, Path.Combine("Reviewers", "Rita.json"));
      Assert.AreEqual(2, await TestHost.Send(new RemoveItemCommand(team.Id)));
    }

    [TestMethod]
    public async Task WrongParent_SaysWhereItGoes() {
      var group = Installed(AItemType.WorkGroupModel);
      var error = await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddTeamMemberCommand(group, "Rita")));
      StringAssert.Contains(error.Message, $"byType {(int)AItemType.TeamModel}");
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddWorkGroupCommand(TestHost.Session.MachineId, "Loose")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddDeskCommand(int.MaxValue, "Nowhere")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddDeskRoleCommand(group, "Editor")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddTodoCommand(group, "Todo", "")));
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AddDeskCommand(group, " ")));
    }

    [TestMethod]
    public async Task NewTodo_WaitsAndKnowsWhereItCameFrom() {
      var desk = await Desk(enabled: true);
      var first = (await TestHost.Send(new AddTodoCommand(desk, "First", "one\ntwo"))).Id;
      var todo = await TestHost.Load((await TestHost.Send(new AddTodoCommand(desk, "Second", "", RefItemId: desk, FromTodoId: first))).Id);
      Assert.AreEqual((desk, first, 2), (todo.PropInt(Cx.ItReferenceItem), todo.PropInt(Cx.ItFromTodo), todo.PropInt(Cx.ItTodoDepth)));
      Assert.AreEqual((int)AItemType.TodoNotStarted, todo.PropInt(Cx.ItStatus));
      Assert.IsFalse(todo.Prop(Cx.ItConfirmedReady).AsBoolean());
      Assert.AreEqual("one" + Environment.NewLine + "two", (await TestHost.Load(first)).Prop(Cx.ItUserPromptTemplate));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddTodoCommand(desk, "Third", "", RefItemId: int.MaxValue)));
    }

    /// <summary>Code with braces in it reaches the agent as it was written.</summary>
    [TestMethod]
    public async Task Prompt_IsPlainText() {
      var role = (await TestHost.Send(new AddDeskRoleCommand(Installed(AItemType.DeskRolesModel), "Reader"))).Id;
      await InApp.Save(role, Cx.ItRoleCommands, ((int)Core.Entities.ACmd.CmdGetItem).ToString());
      var desk = await Desk(enabled: true);
      await InApp.Save(desk, Cx.ItDeskRole, role.ToString());
      const string prompt = "Replace {{ model.todo.name }} and {%{ this }%}.";
      var todo = (await TestHost.Send(new AddTodoCommand(desk, "Braces", prompt))).Id;
      await TestHost.Send(new SetTodoReadyCommand(todo));
      Assert.AreEqual(prompt, (await TestHost.Send(new CheckInCommand(todo))).Request);
    }

    [TestMethod]
    public async Task Ready_IsOnlyForATodoThatWaitsOnAnEnabledDesk() {
      var desk = await Desk(enabled: false);
      var todo = (await TestHost.Send(new AddTodoCommand(desk, "Todo", "Do it."))).Id;
      var error = await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new SetTodoReadyCommand(todo)));
      StringAssert.Contains(error.Message, "owner");
      Assert.IsFalse((await TestHost.Load(todo)).Prop(Cx.ItConfirmedReady).AsBoolean());

      await InApp.Save(desk, Cx.ItEnabled, "True");
      await TestHost.Send(new SetTodoReadyCommand(todo));
      Assert.IsTrue((await TestHost.Load(todo)).Prop(Cx.ItConfirmedReady).AsBoolean());
      StringAssert.Contains((await TestHost.Send(new SetTodoReadyCommand(todo))).Note, "already");
      Assert.AreEqual(1, await TestHost.Query(db => db.ChangeLogs.CountAsync(c => c.ItemId == todo && c.Field == Cx.ItConfirmedReady)));

      await InApp.Save(todo, Cx.ItStatus, ((int)AItemType.TodoCompleteForward).ToString());
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new SetTodoReadyCommand(todo)));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new SetTodoReadyCommand(desk)));
    }

    private static async Task<int> Desk(bool enabled) {
      var desk = (await TestHost.Send(new AddDeskCommand(Installed(AItemType.WorkGroupModel), "Desk"))).Id;
      await InApp.Save(desk, Cx.ItEnabled, enabled.ToString());
      return desk;
    }

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;
  }
}
