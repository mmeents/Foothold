using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Service;
using Foothold.Core.Tools;
using Foothold.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Foothold.Tests.Handlers.Todos {

  /// <summary>Through the tools themselves, because that is where the guard is. A desk whose role can only read.</summary>
  [TestClass]
  public sealed class CheckInTests {
    private readonly ISummaryToolsHandler _tools = ActivatorUtilities.CreateInstance<SummaryToolsHandler>(TestHost.Services);
    private int _desk, _role, _todo;

    [TestInitialize]
    public async Task PutATodoOnADesk() {
      TestHost.Services.GetRequiredService<ToolGuard>().TodoId = 0;
      _role = await Child(Installed(AItemType.DeskRolesModel), AItemType.DeskRoleModel, "Reader");
      _desk = await Child(Installed(AItemType.WorkGroupModel), AItemType.DeskModel, "Reading");
      _todo = await Child(_desk, AItemType.TodoModel, "Read it");
      await InApp.Save(_role, Cx.ItRoleCommands, Ids(ACmd.CmdGetItem, ACmd.CmdSearch));
      await InApp.Save(_desk, Cx.ItDeskRole, _role.ToString());
      await InApp.Save(_desk, Cx.ItEnabled, "True");
      await InApp.Save(_desk, Cx.ItSystemPromptTemplate, "You are at {{model.desk}}.");
      await InApp.Save(_todo, Cx.ItUserPromptTemplate, "Do {{model.todo.name}}.");
      await InApp.Save(_todo, Cx.ItConfirmedReady, "True");
    }

    [TestMethod]
    public async Task CheckIn_GivesTheInstructionsAndUnlocksTheRolesTools() {
      Refused(await _tools.GetItem(_todo, 1, 1, ""), "checkIn");
      Worked(await _tools.Help());

      var result = Worked(await _tools.CheckIn(_todo)).GetProperty("Result");
      Assert.AreEqual("Reader", result.GetProperty("Role").GetString());
      Assert.AreEqual("You are at Reading.", result.GetProperty("Instructions").GetString());
      Assert.AreEqual("Do Read it.", result.GetProperty("Request").GetString());
      CollectionAssert.AreEqual(new[] { "getItem", "search", "completeTodo", "rejectTodo" },
        result.GetProperty("Tools").EnumerateArray().Select(t => t.GetString()).ToArray());
      Assert.AreEqual(_todo, (await TestHost.Load(_desk)).PropInt(Cx.ItCurrentTodo));

      Worked(await _tools.GetItem(_todo, 1, 1, ""));
      Refused(await _tools.UpdateItemName(_todo, "Mine"), "not one of this desk's tools");
      Worked(await _tools.CheckIn(_todo));               // again, as after a restart
    }

    [TestMethod]
    public async Task ClosingTheTodo_LocksTheTools() {
      Worked(await _tools.CheckIn(_todo));
      Refused(await _tools.CompleteTodo(_desk, "Done", 0), "the only one you can close");
      Worked(await _tools.CompleteTodo(_todo, "Done", 0));
      Refused(await _tools.GetItem(_todo, 1, 1, ""), "locked");
      Refused(await _tools.CheckIn(_todo), "already closed");
    }

    /// <summary>How the owner gives a standing pass: a desk no line works on, with a role that can't close.</summary>
    [TestMethod]
    public async Task DisabledDesk_CanLeaveOutClosing() {
      await InApp.Save(_desk, Cx.ItEnabled, "False");
      Worked(await _tools.CheckIn(_todo));
      Worked(await _tools.GetItem(_todo, 1, 1, ""));
      Refused(await _tools.CompleteTodo(_todo, "Done", 0), "not one of this desk's tools");
      Refused(await _tools.RejectTodo(_todo, "No"), "not one of this desk's tools");
    }

    [TestMethod]
    public async Task RoleChange_WorksAtOnce() {
      Worked(await _tools.CheckIn(_todo));
      await InApp.Save(_role, Cx.ItRoleCommands, Ids(ACmd.CmdUpdateItemName, ACmd.CmdReviewPass));
      Worked(await _tools.UpdateItemName(_todo, "Read it well"));
      Refused(await _tools.GetItem(_todo, 1, 1, ""), "not one of this desk's tools");
      Refused(await _tools.CompleteTodo(_todo, "Done", 0), "not one of this desk's tools");    // this role closes with a review
    }

    [TestMethod]
    public async Task CheckIn_NeedsAReadyTodoAFreeDeskAndARole() {
      var second = await Child(_desk, AItemType.TodoModel, "Second");
      Refused(await _tools.CheckIn(second), "not marked Ready");
      await InApp.Save(second, Cx.ItConfirmedReady, "True");
      Worked(await _tools.CheckIn(_todo));
      Refused(await _tools.CheckIn(second), "still working on");
      Worked(await _tools.GetItem(_todo, 1, 1, ""));      // the refusal didn't end the first check-in

      await InApp.Save(_todo, Cx.ItStatus, ((int)AItemType.TodoFailedForward).ToString());    // closed by hand: the desk still points at it
      Worked(await _tools.CheckIn(second));

      Refused(await _tools.CheckIn(_desk), "no todo");
      await InApp.Save(_desk, Cx.ItDeskRole, "");
      Refused(await _tools.CheckIn(second), Cx.ItDeskRole);
    }

    /// <summary>Whatever the role allows, an agent can't give itself more or close a todo around the tools for it.</summary>
    [TestMethod]
    public async Task WhatTheGuardGoesBy_CannotBeSetByATool() {
      await InApp.Save(_role, Cx.ItRoleCommands, Ids(ACmd.CmdUpdateItemProperty));
      Worked(await _tools.CheckIn(_todo));
      Refused(await _tools.UpdateItemProperty(_role, Cx.ItRoleCommands, Ids(ACmd.CmdAddFile)), "owner");
      Refused(await _tools.UpdateItemProperty(_desk, Cx.ItDeskRole, _role.ToString()), "owner");
      Refused(await _tools.UpdateItemProperty(_desk, Cx.ItCurrentTodo, ""), "checkIn");
      Refused(await _tools.UpdateItemProperty(_todo, Cx.ItStatus, ((int)AItemType.TodoCompleteForward).ToString()), "completeTodo");

      // Nor can it let itself in at another desk.
      var other = await Child(_desk, AItemType.TodoModel, "Other");
      Refused(await _tools.UpdateItemProperty(other, Cx.ItConfirmedReady, "true"), "owner");
      Refused(await _tools.UpdateItemProperty(other, Cx.ItStatus, ((int)AItemType.TodoInProgress).ToString()), "checkIn");
      Worked(await _tools.UpdateItemProperty(_desk, Cx.ItMaxAttempts, "2"));
    }

    /// <summary>A manager's desk makes a desk and gives work to one, but can't give either more tools or open a closed one.</summary>
    [TestMethod]
    public async Task ManagementTools_GiveOutWorkButNoRights() {
      await InApp.Save(_role, Cx.ItRoleCommands, Ids(ACmd.CmdAddWorkGroup, ACmd.CmdAddDeskRole, ACmd.CmdAddDesk, ACmd.CmdAddTodo,
        ACmd.CmdSetTodoReady, ACmd.CmdAddTeam, ACmd.CmdAddTeamMember, ACmd.CmdUpdateItemProperty));
      Worked(await _tools.CheckIn(_todo));
      static int IdOf(JsonElement result) => result.GetProperty("Result").GetProperty("Id").GetInt32();

      var todo = IdOf(Worked(await _tools.AddTodo(_desk, "Next", "Do it.", 0)));
      Assert.AreEqual(_todo, (await TestHost.Load(todo)).PropInt(Cx.ItFromTodo));
      Refused(await _tools.UpdateItemProperty(todo, Cx.ItConfirmedReady, "true"), "setTodoReady");
      Worked(await _tools.SetTodoReady(todo));

      var group = IdOf(Worked(await _tools.AddWorkGroup(Installed(AItemType.WorkGroupModel), "Group")));
      var desk = IdOf(Worked(await _tools.AddDesk(group, "Desk")));
      var role = IdOf(Worked(await _tools.AddDeskRole(Installed(AItemType.DeskRolesModel), "Role")));
      Refused(await _tools.UpdateItemProperty(role, Cx.ItRoleCommands, Ids(ACmd.CmdAddFile)), "owner");
      Refused(await _tools.UpdateItemProperty(desk, Cx.ItDeskRole, _role.ToString()), "owner");
      Refused(await _tools.SetTodoReady(IdOf(Worked(await _tools.AddTodo(desk, "Not yet", "", 0)))), "owner");

      var team = IdOf(Worked(await _tools.AddTeam(Installed(AItemType.TeamModel), "Team")));
      var member = IdOf(Worked(await _tools.AddTeamMember(team, "Member")));
      Worked(await _tools.UpdateItemProperty(desk, Cx.ItOperator, member.ToString()));
    }

    private static JsonElement Worked(string json) {
      var result = JsonDocument.Parse(json).RootElement;
      Assert.IsTrue(result.GetProperty("Success").GetBoolean(), json);
      return result;
    }

    private static void Refused(string json, string because) {
      var result = JsonDocument.Parse(json).RootElement;
      Assert.IsFalse(result.GetProperty("Success").GetBoolean(), json);
      StringAssert.Contains(result.GetProperty("ErrorMsg").GetString()!, because);
    }

    private static string Ids(params ACmd[] commands) => string.Join(",", commands.Select(c => (int)c));

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Child(int parentId, AItemType type, string name) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, name))).Id;
  }
}
