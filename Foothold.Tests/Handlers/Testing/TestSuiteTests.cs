using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Testing;
using Foothold.Core.Models;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Testing {

  /// <summary>
  /// Runs the real dotnet, on a stand-in for a test project: a few MSBuild targets that need no restore, and a results
  /// file like the one that a real run writes.
  /// </summary>
  [TestClass]
  public sealed class TestSuiteTests {
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task PassingRun_IsKeptBelowItsSuite() {
      var suite = await Suite(test: Results(passed: 2, failed: 0));
      var run = await TestHost.Send(new RunTestsCommand(suite, (int)ACmd.CmdRunTests));
      Assert.AreEqual(("TestSuitePassed", 2, 0, 1, "2 passed, 1 skipped"), (run.Status, run.Passed, run.Failed, run.Skipped, run.Summary), run.Problems);
      Assert.IsNull(run.Problems);

      var result = await TestHost.Load(run.TestResultId);
      Assert.AreEqual(((int?)suite, (int)AItemType.TestResultModel, "Run 1: 2 passed, 1 skipped"), ((int?)result.ParentId, result.ItemTypeId, result.Name));
      Assert.AreEqual((AItemType.TestSuitePassed.AsIntString(), "0", "2"),
        (result.Prop(Cx.ItStatus), result.Prop(Cx.ItExitCode), result.Prop(Cx.ItPassedCount)));
      StringAssert.Contains(result.Content, "> dotnet test");

      var changes = await TestHost.Query(db => db.ChangeLogs.AsNoTracking().Where(c => c.ItemId == run.TestResultId).OrderBy(c => c.Id).ToListAsync());
      CollectionAssert.AreEqual(new[] { ChangeLogExt.Added, Cx.ItStatus }, changes.Select(c => c.Field).ToArray());
      Assert.IsTrue(changes.All(c => c.CommandId == (int)ACmd.CmdRunTests));
    }

    [TestMethod]
    public async Task FailingRun_SaysWhichTestAndWhere() {
      var suite = await Suite(test: Results(passed: 1, failed: 1) + "<Error Text=\"Tests failed\" />");
      var run = await TestHost.Send(new RunTestsCommand(suite));
      Assert.AreEqual(("TestSuiteFailed", "1 of 2 failed"), (run.Status, run.Summary));
      StringAssert.StartsWith(run.Problems, "MathTests.Breaks: Expected 1.");
      StringAssert.Contains(run.Problems, "MathTests.cs:line 12");
      StringAssert.Contains((await TestHost.Load(run.TestResultId)).Content, "- MathTests.Breaks: Expected 1.");
    }

    [TestMethod]
    public async Task BrokenBuild_SaysWhatTheErrorIs() {
      var suite = await Suite(build: "<Error Code=\"CS0001\" File=\"A.cs\" Text=\"Bad code\" />");
      var run = await TestHost.Send(new RunTestsCommand(suite));
      Assert.AreEqual("TestSuiteBuildFailed", run.Status);
      StringAssert.Contains(run.Problems, "CS0001: Bad code");
    }

    /// <summary>dotnet says it went well when a filter matches nothing.</summary>
    [TestMethod]
    public async Task RunWithoutTests_IsNotAPass() {
      var run = await TestHost.Send(new RunTestsCommand(await Suite()));
      Assert.AreEqual("TestSuiteFailed", run.Status);
      StringAssert.Contains(run.Problems, "No tests were run");
    }

    [TestMethod]
    public async Task Suite_NeedsAProjectAndAFolder() {
      var file = await _project.Add("a.txt", "a");
      await Assert.ThrowsAsync<ArgumentException>(() => Add(_project.ProjectId, _project.Full("a.txt")));
      await Assert.ThrowsAsync<FileNotFoundException>(() => Add(_project.ProjectId, _project.Full("Gone.csproj")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => Add(file, _project.Full("Gone.csproj")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new RunTestsCommand(file)));
    }

    /// <summary>Or it could make a run leave out what fails, or call a failed one passed.</summary>
    [TestMethod]
    public async Task Agent_CannotChangeWhatIsTestedOrWhatWasFound() {
      var suite = await Suite();
      var run = await TestHost.Send(new RunTestsCommand(suite));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new UpdateItemPropertyCommand(suite, Cx.ItFilter, "Name~Easy")));
      await Assert.ThrowsAsync<InvalidOperationException>(() =>
        TestHost.Send(new UpdateItemPropertyCommand(run.TestResultId, Cx.ItStatus, AItemType.TestSuitePassed.AsIntString())));
      await TestHost.Send(new UpdateItemNameCommand(suite, "Mine"));
      Assert.AreEqual(_project.Full("tests/Fake.csproj"), (await TestHost.Load(suite)).FilePath);
    }

    [TestMethod]
    public async Task RenamedFolder_TakesTheSuitesPathAlong() {
      var suite = await Suite();
      await TestHost.Send(new UpdateItemNameCommand(await _project.IdOf("tests"), "checks"));
      Assert.AreEqual(_project.Full("checks/Fake.csproj"), (await TestHost.Load(suite)).FilePath);
    }

    private static Task<ItemDto> Add(int folderId, string path) => TestHost.Send(new AddTestSuiteCommand(folderId, path));

    private async Task<int> Suite(string build = "", string test = "") {
      await _project.Add("tests/Fake.csproj", $"""
        <Project DefaultTargets="Build">
          <Target Name="Restore" />
          <Target Name="Build">{build}</Target>
          <Target Name="VSTest">{test}</Target>
        </Project>
        """);
      return (await Add(await _project.IdOf("tests"), _project.Full("tests/Fake.csproj"))).Id;
    }

    // Writes the results file, and returns the MSBuild task that puts it where a test run would.
    private string Results(int passed, int failed) {
      var failure = failed == 0 ? "" : """
        <UnitTestResult testId="2" testName="Breaks" outcome="Failed"><Output><ErrorInfo>
          <Message>Expected 1.</Message>
          <StackTrace>   at Lib.Assert()
           at My.Tests.MathTests.Breaks() in C:\My\MathTests.cs:line 12</StackTrace>
        </ErrorInfo></Output></UnitTestResult>
        """;
      _project.Write("tests/results.xml", $"""
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results><UnitTestResult testId="1" testName="Works" outcome="Passed" />{failure}</Results>
          <TestDefinitions><UnitTest id="2" name="Breaks"><TestMethod className="My.Tests.MathTests" name="Breaks" /></UnitTest></TestDefinitions>
          <ResultSummary><Counters total="{passed + failed + 1}" executed="{passed + failed}" passed="{passed}" failed="{failed}" /></ResultSummary>
        </TestRun>
        """);
      return "<Copy SourceFiles=\"results.xml\" DestinationFiles=\"$(VSTestResultsDirectory)/run.trx\" />";
    }
  }
}
