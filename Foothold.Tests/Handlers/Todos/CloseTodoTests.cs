using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Templates;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Models;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Todos {

  /// <summary>A desk that sends on to Next and back to Back, with one todo in progress and one attempt running.</summary>
  [TestClass]
  public sealed class CloseTodoTests {
    private int _desk, _next, _back, _todo, _attempt;

    [TestInitialize]
    public async Task PutATodoToWork() {
      var root = TestHost.FreshInstall.Single(i => i.Type == AItemType.WorkGroupModel).Id;
      var group = await Child(root, AItemType.WorkGroupModel, "Closing");
      _desk = await Child(group, AItemType.DeskModel, "Work");
      _next = await Child(group, AItemType.DeskModel, "Next");
      _back = await Child(group, AItemType.DeskModel, "Back");
      _todo = await Child(_desk, AItemType.TodoModel, "Write it");
      await Set(_next, Cx.ItEnabled, "true");
      await Set(_desk, Cx.ItOnSuccessSendTo, _next.ToString());
      await Set(_desk, Cx.ItOnPushbackSendTo, _back.ToString());
      await Set(_todo, Cx.ItUserPromptTemplate, "Do {{model.todo.name}} well.");
      await InApp.Save(_todo, Cx.ItStatus, ((int)AItemType.TodoInProgress).ToString());
      await InApp.Save(_desk, Cx.ItCurrentTodo, _todo.ToString());
      _attempt = (await TestHost.Send(new CreateItemCommand(_todo, (int)AItemType.TodoAttemptModel, "Take 1", null, null)))!.Id;
    }

    [TestMethod]
    public async Task Complete_FreesTheDeskAndSendsTheNoteOn() {
      const string note = "Uses {{ braces }} and }%} too.";
      var result = await TestHost.Send(new CompleteTodoCommand(_todo, note));
      Assert.AreEqual(("Next", (string?)null), (result.NextDesk, result.Note));
      await AssertClosed(AItemType.TodoCompleteForward, note);

      var next = await TestHost.Load(result.NextTodoId!.Value);
      Assert.AreEqual((_next, $"Write it fromId:{_todo}"), (next.ParentId, next.Name));
      Assert.IsTrue(next.Prop(Cx.ItConfirmedReady).AsBoolean());
      Assert.AreEqual((_todo, _todo, 2), (next.PropInt(Cx.ItFromTodo), next.PropInt(Cx.ItReferenceItem), next.PropInt(Cx.ItTodoDepth)));
      Assert.AreEqual(next.Id, (await TestHost.Load(_attempt)).PropInt(Cx.ItContinueTodo));
      var prompt = await Rendered(next);
      StringAssert.StartsWith(prompt, $"TodoId: {next.Id} Write it");
      StringAssert.Contains(prompt, note);
    }

    [TestMethod]
    public async Task ProducedItem_IsWhatTheNextTodoIsAbout() {
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new CompleteTodoCommand(_todo, "Done", -5)));
      await AssertOpen();
      var result = await TestHost.Send(new CompleteTodoCommand(_todo, "Done", _back));
      var next = await TestHost.Load(result.NextTodoId!.Value);
      Assert.AreEqual(_back, next.PropInt(Cx.ItReferenceItem));
      Assert.AreEqual((int)AItemType.DeskModel, next.Properties.Single(p => p.Name == Cx.ItReferenceItem).ReferenceItemTypeId);
      StringAssert.Contains(next.Name, "Back");
    }

    [TestMethod]
    public async Task Reject_GoesBackAndWaitsForADisabledDesk() {
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new RejectTodoCommand(_todo, " ")));
      var result = await TestHost.Send(new RejectTodoCommand(_todo, "No source."));
      await AssertClosed(AItemType.TodoAbortedPushBack, "No source.");
      StringAssert.Contains(result.Note!, "not enabled");
      var next = await TestHost.Load(result.NextTodoId!.Value);
      Assert.AreEqual((_back, $"Rejected: Write it fromId:{_todo}"), (next.ParentId, next.Name));
      Assert.IsFalse(next.Prop(Cx.ItConfirmedReady).AsBoolean());
    }

    [TestMethod]
    public async Task Review_SendsTheOriginalRequestAlong() {
      var result = await TestHost.Send(new ReviewFailCommand(_todo, "Too long.", "Cut it in half."));
      await AssertClosed(AItemType.TodoAbortedPushBack, "Cut it in half.");
      var next = await TestHost.Load(result.NextTodoId!.Value);
      Assert.AreEqual(_back, next.ParentId);
      var prompt = await Rendered(next);
      foreach (var part in new[] { "Do Write it well.", "Too long.", "Cut it in half." }) StringAssert.Contains(prompt, part);
    }

    [TestMethod]
    public async Task ReviewPass_GoesOnWithoutNotes() {
      var result = await TestHost.Send(new ReviewPassCommand(_todo, ""));
      await AssertClosed(AItemType.TodoCompleteForward, "Passed.");
      StringAssert.Contains(await Rendered(await TestHost.Load(result.NextTodoId!.Value)), "Do Write it well.");
    }

    [TestMethod]
    public async Task OnlyTheCurrentTodo_CanBeClosedAndOnlyOnce() {
      var other = await Child(_desk, AItemType.TodoModel, "Other");
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new CompleteTodoCommand(other, "Done")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new CompleteTodoCommand(_desk, "Done")));

      var both = await Task.WhenAll(Try(), Try());
      Assert.AreEqual(1, both.Count(ok => ok));
      Assert.AreEqual(1, await TestHost.Query(db => db.Items.CountAsync(i => i.ParentId == _next)));

      async Task<bool> Try() {
        try {
          await TestHost.Send(new CompleteTodoCommand(_todo, "Done"));
          return true;
        } catch (InvalidOperationException) {
          return false;
        }
      }
    }

    [TestMethod]
    public async Task DeskWithoutANextDesk_SendsToTheLogDesk() {
      await Set(_desk, Cx.ItOnSuccessSendTo, "");
      var result = await TestHost.Send(new CompleteTodoCommand(_todo, "Done"));
      StringAssert.Contains(result.Note!, Cx.ItOnSuccessSendTo);
      Assert.AreEqual(LogDesk, (await TestHost.Load(result.NextTodoId!.Value)).ParentId);
    }

    [TestMethod]
    public async Task Fail_WorksOffTheDeskAndLeavesTheNextForTheOwner() {
      await InApp.Save(_desk, Cx.ItCurrentTodo, "");
      var result = await TestHost.Send(new FailTodoCommand(_todo, "Three takes."));
      await AssertClosed(AItemType.TodoFailedForward, "Three takes.");
      var next = await TestHost.Load(result.NextTodoId!.Value);
      Assert.AreEqual(LogDesk, next.ParentId);
      Assert.IsFalse(next.Prop(Cx.ItConfirmedReady).AsBoolean());

      var again = await TestHost.Send(new FailTodoCommand(_todo, "Once more."));
      Assert.IsNull(again.NextTodoId);
      await AssertClosed(AItemType.TodoFailedForward, "Once more.");
    }

    private static int LogDesk => TestHost.FreshInstall.Single(i => i.Type == AItemType.DeskLogModel).Id;

    private async Task AssertClosed(AItemType status, string reason) {
      var todo = await TestHost.Load(_todo);
      Assert.AreEqual((int)status, todo.PropInt(Cx.ItStatus));
      StringAssert.Contains(todo.Prop(Cx.ItCloseReason), reason);
      Assert.AreEqual("", (await TestHost.Load(_desk)).Prop(Cx.ItCurrentTodo));
    }

    private async Task AssertOpen() {
      Assert.AreEqual((int)AItemType.TodoInProgress, (await TestHost.Load(_todo)).PropInt(Cx.ItStatus));
      Assert.AreEqual(_todo, (await TestHost.Load(_desk)).PropInt(Cx.ItCurrentTodo));
    }

    private static Task<string> Rendered(ItemDto todo) =>
      TestHost.Send(new RenderFieldTemplate(todo.Properties.Single(p => p.Name == Cx.ItUserPromptTemplate)));

    private static async Task<int> Child(int parentId, AItemType type, string name) =>
      (await TestHost.Send(new AddChildItemCommand(parentId, type, name))).Id;

    private static Task Set(int id, string name, string value) => TestHost.Send(new UpdateItemPropertyCommand(id, name, value));
  }
}
