using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Patterns;
using Foothold.Core.Tools;
using Foothold.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Foothold.Tests.Handlers.Patterns {

  [TestClass]
  public sealed class PatternTests {
    private TempProject _project = null!;
    private int _pattern;

    [TestInitialize]
    public async Task CreatePattern() {
      _project = await TempProject.Create();
      _pattern = (await TestHost.Send(new AddPatternCommand(_project.ProjectId, "Stories"))).Id;
    }

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task Options_AreSplitAtCommasOutsideQuotes() {
      async Task Expect(string text, params string[] options) =>
        CollectionAssert.AreEqual(options, (await Dimension(Guid.NewGuid().ToString(), text)).Options!.ToArray(), text);
      await Expect("red, green ,blue", "red", "green", "blue");
      await Expect("\"a\", \"b\"", "a", "b");
      await Expect("\"slow, then fast\", steady", "slow, then fast", "steady");
      await Expect("one\r\ntwo\n\nthree,", "one", "two", "three");
      await Expect("same, Same, , other", "same", "other");
      await Expect("5\" pipe\nhose", "5 pipe", "hose");
      await Expect("a, \"never closed", "a", "never closed");
      await Expect("");
    }

    [TestMethod]
    public async Task EveryOption_GetsItsTurn() {
      await Dimension("Mood", "calm, tense, funny");
      await Dimension("Place", "sea, city");
      var moods = new List<string>();
      var places = new List<string>();
      for (var i = 0; i < 6; i++) {
        var draw = await Next();
        CollectionAssert.AreEqual(new[] { "Mood", "Place" }, draw.Values.Keys.ToArray());
        moods.Add(draw.Values["Mood"]);
        places.Add(draw.Values["Place"]);
      }
      Assert.AreEqual(3, moods.Take(3).Distinct().Count());
      Assert.IsTrue(moods.GroupBy(m => m).All(g => g.Count() == 2) && places.GroupBy(p => p).All(g => g.Count() == 3));
    }

    [TestMethod]
    public async Task Draw_IsKeptWithItsValuesAndWhoItWasFor() {
      await Dimension("Mood", "calm");
      var desk = await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      var draw = await TestHost.Send(new GetNextDrawCommand(_pattern, todo));
      Assert.AreEqual(("Draw 1", "Issued", "Stories"), (draw.Name, draw.Status, draw.Pattern));
      var item = await TestHost.Load(draw.DrawId);
      Assert.AreEqual(("calm", todo, TestHost.Provider, (int?)_pattern), (item.Prop("Mood"), item.PropInt(Cx.ItTodoItem), item.Prop(Cx.ItAddedBy), item.ParentId));
      Assert.AreEqual("Draw 2", (await Next()).Name);
    }

    [TestMethod]
    public async Task RejectedDraw_IsReplacedOnce() {
      await Dimension("Mood", "calm, tense");
      var first = await Next();
      var second = await TestHost.Send(new RejectDrawCommand(first.DrawId));
      Assert.AreNotEqual(first.Values["Mood"], second.Values["Mood"]);
      var item = await TestHost.Load(first.DrawId);
      Assert.AreEqual(((int)AItemType.DrawRejected, second.DrawId), (item.PropInt(Cx.ItDrawStatus), item.PropInt(Cx.ItReplacedBy)));
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new RejectDrawCommand(first.DrawId)))).Message, second.DrawId.ToString());
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AcceptDrawCommand(first.DrawId, 0)));
      Assert.AreEqual("Draw 3", (await Next()).Name);
    }

    [TestMethod]
    public async Task AcceptedDraw_KnowsWhatWasMade() {
      await Dimension("Mood", "calm");
      var draw = await Next();
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AcceptDrawCommand(draw.DrawId, int.MaxValue)));
      var file = await _project.Add("story.md", "Once");
      Assert.AreEqual("Accepted", (await TestHost.Send(new AcceptDrawCommand(draw.DrawId, file))).Status);
      Assert.AreEqual(file, (await TestHost.Load(draw.DrawId)).PropInt(Cx.ItProduced));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new RejectDrawCommand(draw.DrawId)));
    }

    [TestMethod]
    public async Task IncompletePattern_DrawsNothing() {
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(Next)).Message, "no dimensions");
      await Dimension("Mood", "calm");
      var empty = await Dimension("Place", "");
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(Next)).Message, "Place");
      await TestHost.Send(new AddPatDimOptionCommand(empty.Id, "sea, in winter"));
      var draw = await Next();
      Assert.AreEqual(("Draw 1", "sea, in winter"), (draw.Name, draw.Values["Place"]));
    }

    /// <summary>The names become properties of a draw, next to its own.</summary>
    [TestMethod]
    public async Task DimensionNames_MustFitADraw() {
      var mood = await Dimension("Mood", "calm");
      await Assert.ThrowsAsync<ArgumentException>(() => Dimension("mood", "tense"));
      await Assert.ThrowsAsync<ArgumentException>(() => Dimension("AddedBy", "me"));
      await Assert.ThrowsAsync<ArgumentException>(() => Dimension(new string('x', 101), "a"));
      await TestHost.Send(new UpdateItemNameCommand(mood.Id, "Produced"));
      await Assert.ThrowsAsync<InvalidOperationException>(Next);
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddPatDimensionCommand(mood.Id, "In a dimension", "a")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddPatternCommand(_pattern, "In a pattern")));
    }

    [TestMethod]
    public async Task NewOption_JoinsInWithoutCatchingUp() {
      var mood = await Dimension("Mood", "calm, tense");
      for (var i = 0; i < 6; i++) await Next();
      await TestHost.Send(new AddPatDimOptionCommand(mood.Id, "funny"));
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AddPatDimOptionCommand(mood.Id, "Funny")));
      var drawn = new List<string>();
      for (var i = 0; i < 3; i++) drawn.Add((await Next()).Values["Mood"]);
      CollectionAssert.AreEquivalent(new[] { "calm", "tense", "funny" }, drawn);
    }

    [TestMethod]
    public async Task Agent_CannotChooseItsOwnValues() {
      var mood = await Dimension("Mood", "calm, tense");
      var draw = await Next();
      Task Set(int item, string name, string value) => TestHost.Send(new UpdateItemPropertyCommand(item, name, value));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Set(draw.DrawId, "Mood", "funny"));
      await Assert.ThrowsAsync<InvalidOperationException>(async () => await Set((await TestHost.Load(mood.Id)).Children.First().Id, Cx.ItIssuedCount, "99"));
      await Set(draw.DrawId, Cx.ItDrawStatus, AItemType.DrawWritten.AsIntString());
      Assert.AreEqual("Accepted", (await TestHost.Send(new AcceptDrawCommand(draw.DrawId, 0))).Status);
    }

    /// <summary>Through the tools: a draw is for the todo that was checked in with.</summary>
    [TestMethod]
    public async Task Tools_DrawForTheTodoThatWasCheckedInWith() {
      await Dimension("Mood", "calm, tense");
      var role = await Add(Installed(AItemType.DeskRolesModel), AItemType.DeskRoleModel);
      var desk = await Add(Installed(AItemType.WorkGroupModel), AItemType.DeskModel);
      var todo = await Add(desk, AItemType.TodoModel);
      await InApp.Save(role, Cx.ItRoleCommands, string.Join(",", (int)ACmd.CmdGetNextDraw, (int)ACmd.CmdRejectDraw, (int)ACmd.CmdAcceptDraw));
      await InApp.Save(desk, Cx.ItDeskRole, role.ToString());
      await InApp.Save(todo, Cx.ItConfirmedReady, "True");
      var tools = ActivatorUtilities.CreateInstance<SummaryToolsHandler>(TestHost.Services);
      StringAssert.Contains(await tools.CheckIn(todo), "\"Success\":true");

      int IdOf(string json) => JsonDocument.Parse(json).RootElement.GetProperty("Result").GetProperty("DrawId").GetInt32();
      var second = IdOf(await tools.RejectDraw(IdOf(await tools.GetNextDraw(_pattern))));
      Assert.AreEqual(todo, (await TestHost.Load(second)).PropInt(Cx.ItTodoItem));
      StringAssert.Contains(await tools.AcceptDraw(second, 0), "\"Status\":\"Accepted\"");
      StringAssert.Contains(await tools.AddPatDimension(_pattern, "Place", "sea"), "not one of this desk's tools");
    }

    private Task<DrawDto> Next() => TestHost.Send(new GetNextDrawCommand(_pattern));

    private Task<PatternPartDto> Dimension(string name, string options) => TestHost.Send(new AddPatDimensionCommand(_pattern, name, options));

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;

    private static async Task<int> Add(int parentId, AItemType type) => (await TestHost.Send(new AddChildItemCommand(parentId, type, "Test " + type))).Id;
  }
}
