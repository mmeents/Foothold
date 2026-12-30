using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.ItemTypes;
using Foothold.Core.Handlers.Surveys;
using Foothold.Core.Service;
using Foothold.Core.Tools;
using Foothold.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Foothold.Tests.Handlers.Surveys {

  /// <summary>One survey: 1 is a choice where A goes on, B jumps to 3 and C ends it. 2 is optional and open, 3 is a choice.</summary>
  [TestClass]
  public sealed class SurveyTests {
    private const int Choice = (int)AItemType.QuestionSingleChoice;
    private const int Open = (int)AItemType.QuestionOpenEnded;

    private TempProject _project = null!;
    private int _survey, _q1, _q2, _q3, _desk;

    [TestInitialize]
    public async Task MakeSurvey() {
      _project = await TempProject.Create();
      var about = await _project.Add("about.txt", "What it is about");
      _survey = (await TestHost.Send(new AddSurveyCommand(_project.ProjectId, "Tools", "2.0", about))).Id;
      _q1 = await Question(Choice, "Do you like it?");
      _q2 = await Question(Open, "Why?", required: false);
      _q3 = await Question(Choice, "Again?");
      await Option(_q1, "Yes", score: 5);
      await Option(_q1, "Some", score: 2, next: _q3);
      await Option(_q1, "No", ends: true);
      await Option(_q3, "Sure", score: 1);
      _desk = (await TestHost.Send(new AddChildItemCommand(Installed(AItemType.WorkGroupModel), AItemType.DeskModel, "Survey desk"))).Id;
    }

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task Parts_GetTheirNumbersAndCodes() {
      Assert.AreEqual(("2.0", (int)AItemType.SurveyDraftState), ((await TestHost.Load(_survey)).Prop(Cx.ItVersion), (await TestHost.Load(_survey)).PropInt(Cx.ItStatus)));
      var question = await TestHost.Load(_q3);
      Assert.AreEqual(("3 - Again?", "3"), (question.Name, question.Prop(Cx.ItNumber)));
      CollectionAssert.AreEqual(new[] { "A - Yes", "B - Some", "C - No" }, (await TestHost.Load(_q1)).Children.OrderBy(c => c.Rank).Select(c => c.Name).ToArray());
      await Assert.ThrowsAsync<ArgumentException>(() => TestHost.Send(new AddQuestionOptionCommand(_q1, "a", "Twice")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Option(_q2, "Open questions have none"));
      await Assert.ThrowsAsync<ArgumentException>(() => Option(_q3, "Back", next: _q1));
      await Assert.ThrowsAsync<ArgumentException>(() => Question(7, "What type?"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddSurveyCommand(_survey, "Not in a survey")));
    }

    [TestMethod]
    public async Task Survey_GoesFromStartToEnd() {
      await OpenIt();
      var todo = await Todo();
      var step = await Start(todo);
      Assert.AreEqual(("InProgress", 0, _q1, "Choice", "What it is about"), (step.Status, step.Passed, step.Question!.Id, step.Question.Type, step.About!.Content));
      CollectionAssert.AreEqual(new[] { "A", "B", "C" }, step.Question.Options!.Select(o => o.Code).ToArray());

      step = await Answer(step, todo, "a", "Because");
      Assert.AreEqual((_q2, "OpenEnded", false), (step.Question!.Id, step.Question.Type, step.Question.Required));
      Assert.AreEqual((step.SubmissionId, _q2, 1), ((await Start(todo)).SubmissionId, (await Start(todo)).Question!.Id, (await Start(todo)).Passed), "it goes on where it was");
      step = await TestHost.Send(new SkipAnswerCommand(step.SubmissionId, _q2, todo));
      Assert.AreEqual(_q3, step.Question!.Id);
      step = await Answer(step, todo, "A");
      Assert.AreEqual(("Finished", 3, (SurveyQuestionDto?)null), (step.Status, step.Passed, step.Question));
      Assert.AreEqual((int)AItemType.SubmissionCompleted, (await TestHost.Load(step.SubmissionId)).PropInt(Cx.ItStatus));
      Assert.AreEqual("Finished", (await Start(todo)).Status);
    }

    [TestMethod]
    public async Task Options_CanBranchOrEndIt() {
      await OpenIt();
      var (jumps, ends) = (await Todo(), await Todo());
      Assert.AreEqual(_q3, (await Answer(await Start(jumps), jumps, "B")).Question!.Id);
      Assert.AreEqual("Finished", (await Answer(await Start(ends), ends, "C")).Status);
    }

    [TestMethod]
    public async Task WrongAnswers_AreRefusedAndChangeNothing() {
      await OpenIt();
      var todo = await Todo();
      var step = await Start(todo);
      StringAssert.Contains((await Assert.ThrowsAsync<ArgumentException>(() => Answer(step, todo, "Z"))).Message, "A, B, C");
      await Assert.ThrowsAsync<ArgumentException>(() => Answer(step, todo, "", "No code"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new SkipAnswerCommand(step.SubmissionId, _q1, todo)));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AddAnswerCommand(step.SubmissionId, _q3, "A", "", todo)));
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(async () => await Answer(step, await Todo(), "A"))).Message, "another todo");
      Assert.AreEqual((_q1, 0), ((await Start(todo)).Question!.Id, (await Start(todo)).Passed));

      var next = await Answer(step, todo, "A");
      await Assert.ThrowsAsync<InvalidOperationException>(() => Answer(step, todo, "A"));      // sent twice
      await Assert.ThrowsAsync<ArgumentException>(() => Answer(next, todo, "A", " "));         // open questions need text
    }

    [TestMethod]
    public async Task OpenSurvey_ChecksThatItCanBeTaken() {
      var empty = (await TestHost.Send(new AddSurveyCommand(_project.ProjectId, "Empty"))).Id;
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new OpenSurveyCommand(empty)))).Message, "no questions");
      var q4 = await Question(Choice, "Nothing to pick");
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(OpenIt)).Message, "has no options");
      var back = await Option(q4, "Back");
      await InApp.Save(back, Cx.ItNextQuestion, _q1.ToString());                               // the owner can, by hand
      StringAssert.Contains((await Assert.ThrowsAsync<InvalidOperationException>(OpenIt)).Message, "not a later question");
      await InApp.Save(back, Cx.ItNextQuestion, "");
      Assert.AreEqual(("Open", 4), ((await OpenIt()).Status, (await OpenIt()).Questions));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Question(Open, "Too late"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Option(_q1, "Too late"));
    }

    [TestMethod]
    public async Task ClosedSurvey_StopsSubmissionsUntilItIsOpenedAgain() {
      await Assert.ThrowsAsync<InvalidOperationException>(async () => await Start(await Todo()));    // a draft
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new CloseSurveyCommand(_survey)));
      await OpenIt();
      var todo = await Todo();
      var step = await Answer(await Start(todo), todo, "A");
      var closed = await TestHost.Send(new CloseSurveyCommand(_survey));
      Assert.AreEqual(("Closed", 1, 1), (closed.Status, closed.Submissions, closed.Abandoned));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Answer(step, todo, "", "Too late"));

      await OpenIt();
      step = await Start(todo);
      Assert.AreEqual(_q2, step.Question!.Id);
      Assert.AreEqual(_q3, (await Answer(step, todo, "", "Just in time")).Question!.Id);
    }

    [TestMethod]
    public async Task Results_CountPerOptionAndScore() {
      await OpenIt();
      var (all, jumps, ends, bad) = (await Todo(), await Todo(), await Todo(), await Todo());
      var step = await Answer(await Start(all), all, "A", "It works");
      step = await Answer(step, all, "", "Fast");
      await Answer(step, all, "A");
      await Answer(await Start(jumps), jumps, "B");
      await Answer(await Start(ends), ends, "C");
      var invalid = await Answer(await Start(bad), bad, "A");
      await InApp.Save(invalid.SubmissionId, Cx.ItStatus, AItemType.SubmissionInvalid.AsIntString());

      var results = await TestHost.Send(new GetSurveyResultsQuery(_survey, ForApp: true));
      Assert.AreEqual(("Open", true, new SubmissionCountsDto(4, 1, 2, 0, 1, 1)), (results.Status, results.Partial, results.Submissions));
      CollectionAssert.AreEqual(new[] { 1, 1, 1 }, results.Questions[0].Options!.Select(o => o.Count).ToArray());
      Assert.AreEqual(1, results.Questions[0].Options![0].ByModel![TestHost.Provider]);
      Assert.AreEqual(("It works", "A"), (results.Questions[0].Texts!.Single().Text, results.Questions[0].Texts!.Single().Code));
      Assert.AreEqual((1, 1, 0), (results.Questions[1].Reached, results.Questions[1].Answered, results.Questions[1].Skipped));
      CollectionAssert.AreEqual(new[] { (6, "Completed"), (2, "InProgress"), (0, "KnockedOut") }, results.Scores!.Select(s => (s.Total, s.Status)).ToArray());
      Assert.IsNull(results.Note);
    }

    [TestMethod]
    public async Task LongResults_StillFitAResponse() {
      await OpenIt();
      for (var i = 0; i < 30; i++) {
        var todo = await Todo();
        await Answer(await Start(todo), todo, "A", new string('x', 5000));
      }
      await TestHost.Send(new CloseSurveyCommand(_survey));
      var results = await TestHost.Send(new GetSurveyResultsQuery(_survey));
      Assert.IsTrue(results.McpLength() <= Cx.resultMcpMaxCharLength, results.McpLength().ToString());
      Assert.AreEqual((30, 30), (results.Questions[0].Options![0].Count, results.Questions[0].Texts!.Count));
      StringAssert.Contains(results.Note, "cut at");

      var forApp = await TestHost.Send(new GetSurveyResultsQuery(_survey, ForApp: true));
      Assert.AreEqual((5000, (string?)null), (forApp.Questions[0].Texts![0].Text.Length, forApp.Note));
    }

    [TestMethod]
    public async Task OpenResults_ShowAnAgentOnlyItsOwnAnswers() {
      await OpenIt();
      var (mine, other) = (await Todo(), await Todo());
      await Answer(await Start(other), other, "C", "Not for others");
      var before = await TestHost.Send(new GetSurveyResultsQuery(_survey, TodoId: mine));
      Assert.AreEqual((3, 1, 0, 0), (before.Questions.Count, before.Submissions.Total, before.Submissions.KnockedOut, before.Questions[0].Reached));
      Assert.IsFalse(before.ToMcpJson().Contains("Not for others") || before.ToMcpJson().Contains("\"Score"), before.ToMcpJson());
      StringAssert.Contains(before.Note, "still open");

      await Answer(await Start(mine), mine, "A", "Mine");
      var after = await TestHost.Send(new GetSurveyResultsQuery(_survey, TodoId: mine));
      Assert.AreEqual((1, "Mine"), (after.Questions[0].Reached, after.Questions[0].Texts!.Single().Text));

      await TestHost.Send(new CloseSurveyCommand(_survey));
      var closed = await TestHost.Send(new GetSurveyResultsQuery(_survey, TodoId: mine));
      Assert.AreEqual((2, 2, (string?)null), (closed.Questions[0].Reached, closed.Scores!.Count, closed.Note));
    }

    [TestMethod]
    public async Task ResultsPage_ShowsCountsAnswersAndScores() {
      var draft = ItemHtml.FromSurvey(await TestHost.Send(new GetSurveyResultsQuery(_survey, ForApp: true)));
      foreach (var expected in new[] { "Draft", "Do you like it?", "→ question 3", "→ ends the survey", "(+5)" }) StringAssert.Contains(draft, expected);
      Assert.IsFalse(draft.Contains("submissions"));

      await OpenIt();
      var (first, second) = (await Todo(), await Todo());
      await Answer(await Start(first), first, "A", "Fast & <b>simple</b>");
      await Answer(await Start(second), second, "C");
      var html = ItemHtml.FromSurvey(await TestHost.Send(new GetSurveyResultsQuery(_survey, ForApp: true)));
      foreach (var expected in new[] { "partial results", "2 submissions: 1 completed, 1 knocked out, 1 in progress", "width: 50%", TestHost.Provider + "</b> chose A",
          "Fast &amp; &lt;b&gt;simple&lt;/b&gt;", "<h2>Scores</h2>", "KnockedOut" })
        StringAssert.Contains(html, expected);
    }

    /// <summary>Or it could open a survey around the check, change what others already answered, or write their answers.</summary>
    [TestMethod]
    public async Task Agent_CannotSetByPropertyWhatTheToolsKeep() {
      Task Set(int item, string name, string value) => TestHost.Send(new UpdateItemPropertyCommand(item, name, value));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Set(_survey, Cx.ItStatus, AItemType.SurveyOpenState.AsIntString()));
      await Set(_q1, Cx.ItQuestion, "Do you like it a lot?");
      await OpenIt();
      await Assert.ThrowsAsync<InvalidOperationException>(() => Set(_q1, Cx.ItQuestion, "Do you hate it?"));
      await Assert.ThrowsAsync<InvalidOperationException>(async () => await Set((await TestHost.Load(_q1)).Children.First().Id, Cx.ItScore, "99"));
      var todo = await Todo();
      var submission = (await Answer(await Start(todo), todo, "A")).SubmissionId;
      await Assert.ThrowsAsync<InvalidOperationException>(() => Set(submission, Cx.ItWaitingOn, "0"));
      await Assert.ThrowsAsync<InvalidOperationException>(async () => await Set((await TestHost.Load(submission)).Children.Single().Id, Cx.ItResponse, "Mine"));
    }

    [TestMethod]
    public async Task QuestionLists_OnlyHaveTheSurveysOwn() {
      var other = (await TestHost.Send(new AddSurveyCommand(_project.ProjectId, "Other"))).Id;
      await TestHost.Send(new AddQuestionCommand(other, "", Open, "Elsewhere", true));
      var option = (await TestHost.Load(_q1)).Children.First().Id;
      var listed = await TestHost.Send(new GetItemsByItemTypeQuery((int)AItemType.QuestionModel, option));
      CollectionAssert.AreEqual(new object[] { _q1, _q2, _q3 }, listed.Select(l => l.Value).ToArray());
    }

    /// <summary>Through the tools: the todo comes from the check-in, and the role decides that this desk only takes surveys.</summary>
    [TestMethod]
    public async Task Tools_AnswerForTheTodoThatWasCheckedInWith() {
      await OpenIt();
      var role = (await TestHost.Send(new AddChildItemCommand(Installed(AItemType.DeskRolesModel), AItemType.DeskRoleModel, "Taker"))).Id;
      await InApp.Save(role, Cx.ItRoleCommands, string.Join(",", (int)ACmd.CmdAddSubmission, (int)ACmd.CmdAddAnswer, (int)ACmd.CmdSkipAnswer));
      await InApp.Save(_desk, Cx.ItDeskRole, role.ToString());
      var todo = await Todo();
      await InApp.Save(todo, Cx.ItConfirmedReady, "True");
      var tools = ActivatorUtilities.CreateInstance<SummaryToolsHandler>(TestHost.Services);
      StringAssert.Contains(await tools.CheckIn(todo), "\"Success\":true");

      var step = JsonDocument.Parse(await tools.AddSubmission(_survey)).RootElement.GetProperty("Result");
      var submission = step.GetProperty("SubmissionId").GetInt32();
      Assert.AreEqual(todo, (await TestHost.Load(submission)).PropInt(Cx.ItTodoItem));
      StringAssert.Contains(await tools.AddAnswer(submission, _q1, "C", ""), "\"Status\":\"Finished\"");
      StringAssert.Contains(await tools.CloseSurvey(_survey), "not one of this desk's tools");
    }

    private async Task<int> Question(int type, string text, bool required = true) =>
      (await TestHost.Send(new AddQuestionCommand(_survey, "", type, text, required))).Id;

    private static async Task<int> Option(int question, string text, int score = 0, int next = 0, bool ends = false) =>
      (await TestHost.Send(new AddQuestionOptionCommand(question, "", text, score, next, ends))).Id;

    private Task<SurveyStatusDto> OpenIt() => TestHost.Send(new OpenSurveyCommand(_survey));

    private Task<SubmissionDto> Start(int todo) => TestHost.Send(new AddSubmissionCommand(_survey, todo));

    private static Task<SubmissionDto> Answer(SubmissionDto step, int todo, string code, string text = "") =>
      TestHost.Send(new AddAnswerCommand(step.SubmissionId, step.Question!.Id, code, text, todo));

    private async Task<int> Todo() => (await TestHost.Send(new AddChildItemCommand(_desk, AItemType.TodoModel, "Take the survey"))).Id;

    private static int Installed(AItemType type) => TestHost.FreshInstall.Single(i => i.Type == type).Id;
  }
}
