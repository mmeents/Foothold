using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Gateways;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Models;
using Foothold.Core.Service;
using Foothold.Tests.Service;
using Foothold.Tests.Support;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Foothold.Tests.Handlers.Todos {

  /// <summary>A line's queue and its runs, with a fake Grok as the operator.</summary>
  [TestClass]
  public sealed class RunTodoTests {
    private int _gateway, _member, _role, _desk, _todo;

    [TestInitialize]
    public async Task SetUpADesk() {
      var gateways = Installed(AItemType.GatewaysModel);
      FakeGateway.Grok.Problem = null;
      FakeGateway.Grok.Operator = (_, _) => Task.FromResult("I did it.");
      FakeGateway.Grok.Keys = ["runner"];
      await InApp.Save(gateways, Cx.ItHasGrokPresence, "True");
      await TestHost.Send(new AfterPropertySaveCommand(gateways, [Cx.ItHasGrokPresence]));
      _gateway = await TestHost.Query(db => db.Items      // by parent too: WiringTests makes one of every type elsewhere
        .Where(i => i.ParentId == gateways && i.ItemTypeId == (int)AItemType.PresenceGrokGatewayModel && !i.IsArchived)
        .Select(i => i.Id).SingleAsync());
      await TestHost.Send(new SyncGatewayModelsCommand(_gateway));
      var model = await TestHost.Query(db => db.Items.Where(i => i.ParentId == _gateway && !i.IsArchived).Select(i => i.Id).SingleAsync());

      _member = await Child(Installed(AItemType.TeamModel), AItemType.TeamMemberModel, "Runner");
      _role = await Child(Installed(AItemType.DeskRolesModel), AItemType.DeskRoleModel, "Running");
      _desk = await Child(Installed(AItemType.WorkGroupModel), AItemType.DeskModel, "Line desk");
      _todo = await Child(_desk, AItemType.TodoModel, "Run it");
      await InApp.Save(_member, Cx.ItPresence, model.ToString());
      await InApp.Save(_role, Cx.ItRoleCommands, ((int)ACmd.CmdGetItem).ToString());
      await InApp.Save(_desk, Cx.ItOperator, _member.ToString());
      await InApp.Save(_desk, Cx.ItDeskRole, _role.ToString());
      await InApp.Save(_desk, Cx.ItMaxAttempts, "2");
      await InApp.Save(_desk, Cx.ItEnabled, "True");
      await InApp.Save(_todo, Cx.ItUserPromptTemplate, "Do {{model.todo.name}}.");
      await InApp.Save(_todo, Cx.ItConfirmedReady, "True");
    }

    /// <summary>So that no later test finds this desk in the queue.</summary>
    [TestCleanup]
    public async Task DisableTheDesk() {
      if (_desk != 0) await InApp.Save(_desk, Cx.ItEnabled, "False");      // 0 when the setup failed, and that error says more
    }

    [TestMethod]
    public async Task ClosedByItsOperator_IsDone() {
      FakeGateway.Grok.Operator = async (prompt, _) => {
        StringAssert.Contains(prompt, $"todoId {_todo}");
        await TestHost.Send(new CompleteTodoCommand(_todo, "Done"));
        return "I did it.";
      };
      var result = await TestHost.Send(new RunTodoCommand(_todo));
      Assert.AreEqual((RunTodoOutcome.Closed, "I did it."), (result.Outcome, result.Message));
      var attempt = await TestHost.Load(result.AttemptId!.Value);
      Assert.AreEqual((int)AItemType.RunCompleted, attempt.PropInt(Cx.ItStatus));
      Assert.AreEqual(("Do Run it.", "I did it."), (attempt.Prop(Cx.ItUserPrompt), attempt.Prop(Cx.ItResponse)));
      Assert.IsTrue(attempt.PropInt(Cx.ItContinueTodo) > 0);
      Assert.AreEqual(0, (await Queue()).Count);
    }

    [TestMethod]
    public async Task NotClosed_IsTriedAgainAndThenFailed() {
      var first = await TestHost.Send(new RunTodoCommand(_todo));
      Assert.AreEqual(RunTodoOutcome.TryAgain, first.Outcome);
      Assert.IsTrue((await Queue()).Single().IsStarted);

      var second = await TestHost.Send(new RunTodoCommand(_todo));
      Assert.AreEqual(RunTodoOutcome.GaveUp, second.Outcome);
      Assert.AreEqual((int)AItemType.TodoFailedForward, (await TestHost.Load(_todo)).PropInt(Cx.ItStatus));
      var attempt = await TestHost.Load(second.AttemptId!.Value);
      Assert.AreEqual(("Take 2", (int)AItemType.RanWithoutClose), (attempt.Name, attempt.PropInt(Cx.ItStatus)));
      Assert.IsTrue(attempt.PropInt(Cx.ItContinueTodo) > 0);
    }

    [TestMethod]
    public async Task GatewayProblem_DoesNotUseUpATry() {
      FakeGateway.Grok.Problem = "Not logged in.";
      for (var i = 0; i < 3; i++) {
        var result = await TestHost.Send(new RunTodoCommand(_todo));
        Assert.AreEqual((RunTodoOutcome.GatewayFailed, "Not logged in."), (result.Outcome, result.Message));
      }
      FakeGateway.Grok.Problem = null;
      Assert.AreEqual(RunTodoOutcome.TryAgain, (await TestHost.Send(new RunTodoCommand(_todo))).Outcome);
    }

    [TestMethod]
    public async Task Stopped_LeavesTheTodoFirstInLine() {
      using var stop = new CancellationTokenSource();
      FakeGateway.Grok.Operator = async (_, token) => {
        await stop.CancelAsync();
        await Task.Delay(Timeout.Infinite, token);
        return "";
      };
      using var scope = TestHost.Services.CreateScope();
      var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
      try {
        await mediator.Send(new RunTodoCommand(_todo), stop.Token);
        Assert.Fail("It should have been cancelled.");
      } catch (OperationCanceledException) {
        // What the line expects.
      }
      Assert.IsTrue((await Queue()).Single().IsStarted);
      var status = await TestHost.Query(db => db.ItemProperties.Where(p => p.Item.ParentId == _todo && p.Name == Cx.ItStatus).Select(p => p.Value).SingleAsync());
      Assert.AreEqual(((int)AItemType.RunFailed).ToString(), status);
    }

    [TestMethod]
    public async Task NotSetUp_IsToldAndLeftAlone() {
      await InApp.Save(_member, Cx.ItPresence, Installed(AItemType.PresModelHumanModel).ToString());
      await NotStarted("no line can run");
      await InApp.Save(_desk, Cx.ItOperator, "");
      await NotStarted(Cx.ItOperator);
      await InApp.Save(_role, Cx.ItRoleCommands, "");
      await NotStarted(Cx.ItRoleCommands);
      await InApp.Save(_desk, Cx.ItEnabled, "False");
      await NotStarted("not enabled");
      Assert.AreEqual((int)AItemType.TodoNotStarted, (await TestHost.Load(_todo)).PropInt(Cx.ItStatus));

      async Task NotStarted(string because) {
        var result = await TestHost.Send(new RunTodoCommand(_todo));
        Assert.AreEqual(RunTodoOutcome.NotStarted, result.Outcome);
        StringAssert.Contains(result.Message, because);
      }
    }

    [TestMethod]
    public async Task Queue_HasWhatCanRunNow() {
      var waiting = await Child(_desk, AItemType.TodoModel, "Not ready");
      var later = await Child(_desk, AItemType.TodoModel, "Later");
      await InApp.Save(later, Cx.ItConfirmedReady, "True");
      CollectionAssert.AreEqual(new[] { _todo, later }, (await Queue()).Select(t => t.Id).ToArray());

      await TestHost.Send(new RunTodoCommand(later));       // not closed, so the desk is still on it
      CollectionAssert.AreEqual(new[] { later }, (await Queue()).Select(t => t.Id).ToArray());
      await InApp.Save(_desk, Cx.ItEnabled, "False");
      Assert.AreEqual(0, (await Queue()).Count);
      Assert.AreEqual((int)AItemType.TodoNotStarted, (await TestHost.Load(waiting)).PropInt(Cx.ItStatus));
    }

    [TestMethod]
    public async Task Line_WorksThroughItsQueueAndStopsAtAGatewayError() {
      var second = await Child(_desk, AItemType.TodoModel, "Second");
      await InApp.Save(second, Cx.ItConfirmedReady, "True");
      var worked = new List<int>();
      FakeGateway.Grok.Operator = async (prompt, _) => {
        var id = prompt.Contains($"todoId {_todo}.") ? _todo : second;
        await TestHost.Send(new CompleteTodoCommand(id, "Done"));
        worked.Add(id);
        return "Done.";
      };
      var folder = Directory.CreateTempSubdirectory("FootholdLine").FullName;
      var line = new TodoLine(_gateway, "Test line", TestHost.Services.GetRequiredService<IServiceScopeFactory>(), _ => { }, folder) {
        IdleTime = TimeSpan.FromMilliseconds(50)
      };
      try {
        line.Start();
        await TodoLineTests.Until(() => worked.Count == 2 && line.Status.State == LineState.Waiting);
        CollectionAssert.AreEqual(new[] { _todo, second }, worked);

        FakeGateway.Grok.Problem = "Not logged in.";
        var third = await Child(_desk, AItemType.TodoModel, "Third");
        await InApp.Save(third, Cx.ItConfirmedReady, "True");
        await TodoLineTests.Until(() => line.Status.State == LineState.Stopped);
        StringAssert.Contains(line.Status.Last, "Not logged in.");
      } finally {
        await line.StopNow();
        Directory.Delete(folder, recursive: true);
      }
    }

    [TestMethod]
    public async Task Preview_ShowsWhatTheOperatorGets() {
      var preview = await TestHost.Send(new PreviewTodoQuery(_todo));
      Assert.AreEqual(("Runner", "Do Run it."), (preview!.Operator, preview.Request));
      Assert.IsTrue(preview.Tools.Contains("completeTodo"));
      Assert.IsTrue((await TestHost.Send(new GetLineGatewaysQuery())).Any(g => g.Id == _gateway));
    }

    private Task<List<QueuedTodoDto>> Queue() => TestHost.Send(new GetLineQueueQuery(_gateway));

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Child(int parentId, AItemType type, string name) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, name))).Id;
  }
}
