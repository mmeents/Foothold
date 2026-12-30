using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using LibGit2Sharp;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Foothold.Core.Handlers.Testing {

  /// <summary>
  /// Builds and tests a suite's project, and keeps the outcome as a test result below the suite. Failing tests, a
  /// broken build and a run that hangs are outcomes too: this only throws when it can't start, or is cancelled.
  /// </summary>
  /// <param name="CommandId">An ACmd, or FromApp.</param>
  public record RunTestsCommand(int TestSuiteId, int CommandId = ChangeLogExt.FromApp) : IMcpRequest, IRequest<TestRunDto>;

  /// <param name="Problems">The failed tests or the build errors. Cut when long: the result item has all of it.</param>
  public record TestRunDto(int TestResultId, string Suite, string Status, string Summary, int Passed, int Failed, int Skipped,
    string Duration, string Commit, string? Problems, string Note);

  public class RunTestsCommandHandler(FootholdDb context, IPublisher publisher, IAppSessionService session, ILogger<RunTestsCommandHandler> logger)
    : IRequestHandler<RunTestsCommand, TestRunDto> {

    private const int DefaultTimeoutSec = 600;
    private const int MaxProblemChars = 12_000;

    public async Task<TestRunDto> Handle(RunTestsCommand request, CancellationToken cancellationToken) {
      var suite = await context.Items.AsNoTracking().Include(i => i.Properties)
        .FirstOrDefaultAsync(i => i.Id == request.TestSuiteId && !i.IsArchived, cancellationToken)
        ?? throw new InvalidOperationException($"Item {request.TestSuiteId} was not found.");
      if (suite.ItemTypeId != (int)AItemType.TestSuiteModel)
        throw new InvalidOperationException($"{suite.Name} is not a test suite. Those are the items of type {(int)AItemType.TestSuiteModel}.");
      if (suite.MachineId != session.MachineId) throw new InvalidOperationException($"{suite.Name} is on another machine.");
      if (!File.Exists(suite.FilePath)) throw new FileNotFoundException($"{suite.Name} tests '{suite.FilePath}', which does not exist.");
      var seconds = suite.PropInt(Cx.ItTimeoutSec);
      var limit = TimeSpan.FromSeconds(seconds > 0 ? seconds : DefaultTimeoutSec);

      var runs = Directory.CreateDirectory(Path.Combine(AppPathExt.CommonAppPath, "testruns")).FullName;
      using var running = LockProject(runs, suite);
      var commit = CommitOf(suite.FilePath);
      var (resultId, name) = await Start(suite, commit, request.CommandId, cancellationToken);

      var clock = Stopwatch.StartNew();
      var folder = Path.Combine(runs, resultId.ToString());
      TestRun run;
      try {
        Directory.CreateDirectory(folder);
        run = await TestRunner.RunAsync(suite.FilePath, suite.Prop(Cx.ItFilter).Trim(), limit, folder, cancellationToken);
      } catch (Exception ex) {
        var problem = ex is OperationCanceledException ? "The run was cancelled." : ex.Message;
        await Finish(suite, resultId, name, request.CommandId, new TestRun(AItemType.TestSuiteFailed, null, 0, 0, 0, clock.Elapsed, [problem], ""));
        throw;
      } finally {
        Remove(folder);                                            // all of it is in the result by then
      }
      await Finish(suite, resultId, name, request.CommandId, run);

      var problems = string.Join(Environment.NewLine, run.Problems);
      return new TestRunDto(resultId, suite.Name, run.Status.ToString(), run.Summary, run.Passed, run.Failed, run.Skipped,
        Seconds(run), commit, problems.Length == 0 ? null : PageBudget.Cut(problems, MaxProblemChars),
        $"The whole output is in item {resultId}.");
    }

    // Two runs of one project would build into the same folder, and share whatever its tests use. The other one can be
    // in another process, so a file does it. Windows lets go of that when a process ends, however it ends.
    private static FileStream LockProject(string runs, Item suite) {
      var file = Path.Combine(runs, $"{ContentHash.Of(suite.FilePath!.ToLowerInvariant())}.lock");
      try {
        return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
      } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
        throw new InvalidOperationException($"The tests of {Path.GetFileName(suite.FilePath)} are being run already. Try again when that is done.", ex);
      }
    }

    // Made before the run, so that it shows in the tree while it goes on.
    private async Task<(int Id, string Name)> Start(Item suite, string commit, int commandId, CancellationToken cancellationToken) {
      var number = await context.Items.CountAsync(i => i.ParentId == suite.Id && i.ItemTypeId == (int)AItemType.TestResultModel, cancellationToken) + 1;
      var name = $"Run {number}";
      var result = await context.AddItemRow(suite.Id, suite.MachineId, AItemType.TestResultModel, name, cancellationToken);
      result.SetProp(Cx.ItCommitSha, commit);
      context.AddChange(result.Id, session.SessionId, commandId, ChangeLogExt.Added, null, "");
      await context.SaveChangesAsync(cancellationToken);
      await publisher.Publish(new ItemsChangedNotification([suite.Id]), cancellationToken);
      return (result.Id, name);
    }

    // Not cancelled with the run: how it ended should be kept too.
    private async Task Finish(Item suite, int resultId, string name, int commandId, TestRun run) {
      var text = new StringBuilder();
      text.AppendLine($"{run.Status}: {run.Summary}");
      if (run.Problems.Count > 0) {                                // first, or an agent has to page through the build for them
        text.AppendLine().AppendLine("## Problems");
        foreach (var problem in run.Problems) text.AppendLine($"- {problem}");
      }
      text.AppendLine().AppendLine("## Output").Append(run.Output);
      var content = text.ToString();

      context.ChangeTracker.Clear();                               // it can be minutes old
      var result = await context.Items.Include(i => i.Properties).SingleAsync(i => i.Id == resultId);
      result.Name = $"{name}: {run.Summary}";
      result.Content = content;
      result.ContentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..16];
      result.Modified = DateTime.UtcNow;
      result.SetProp(Cx.ItExitCode, run.ExitCode?.ToString() ?? "");
      result.SetProp(Cx.ItDuration, Seconds(run));
      result.SetProp(Cx.ItPassedCount, run.Passed.ToString());
      result.SetProp(Cx.ItFailedCount, run.Failed.ToString());
      result.SetProp(Cx.ItSkippedCount, run.Skipped.ToString());
      context.AddChange(resultId, session.SessionId, commandId, Cx.ItStatus, result.Prop(Cx.ItStatus), run.Status.AsIntString());
      result.SetProp(Cx.ItStatus, run.Status.AsIntString());
      await context.SaveChangesAsync();
      await publisher.Publish(new ItemsChangedNotification([suite.Id, resultId]));
    }

    /// <summary>The commit that was tested. Ends in -dirty when tracked files have changed since, because then it isn't quite that one.</summary>
    private string CommitOf(string path) {
      try {
        if (Repository.Discover(Path.GetDirectoryName(path)) is not { } root) return "";
        using var repo = new Repository(root);
        var sha = repo.Head.Tip?.Sha ?? "";
        return sha.Length > 0 && repo.RetrieveStatus(new StatusOptions { IncludeUntracked = false }).IsDirty ? sha + "-dirty" : sha;
      } catch (Exception ex) {
        logger.LogWarning(ex, "Could not read the commit of {Path}", path);      // no reason not to test
        return "";
      }
    }

    private static string Seconds(TestRun run) => FormattableString.Invariant($"{run.Duration.TotalSeconds:0.0}s");

    private static void Remove(string folder) {
      try {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
      } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
        // Something still reads it. It is small, and no later run uses it.
      }
    }
  }
}
