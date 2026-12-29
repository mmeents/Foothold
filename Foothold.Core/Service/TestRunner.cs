using Foothold.Core.Enums;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Foothold.Core.Service {

  /// <param name="Status">One of the TestSuiteRunStatus values, never in progress.</param>
  /// <param name="ExitCode">Of the last dotnet command. Null when it was stopped or never started.</param>
  /// <param name="Problems">The failed tests or the build errors, one entry each. What to read first.</param>
  /// <param name="Output">All that dotnet printed.</param>
  public sealed record TestRun(AItemType Status, int? ExitCode, int Passed, int Failed, int Skipped, TimeSpan Duration,
    IReadOnlyList<string> Problems, string Output) {

    public string Summary => Status switch {
      AItemType.TestSuitePassed => $"{Passed} passed{(Skipped > 0 ? $", {Skipped} skipped" : "")}",
      AItemType.TestSuiteBuildFailed => "build failed",
      AItemType.TestSuiteTimeOut => "timed out",
      _ => Failed > 0 ? $"{Failed} of {Passed + Failed} failed" : "failed"
    };
  }

  /// <summary>
  /// Builds a project or solution and runs its tests with dotnet. A build that fails or a run that hangs is an answer
  /// too, so only the caller cancelling it throws.
  /// </summary>
  public static class TestRunner {
    private const int MaxBuildErrors = 50;
    private const int MaxOutputChars = 200_000;
    // Set by the dotnet that started us, if one did. They would point the new one at the wrong SDK.
    private static readonly string[] Inherited = ["MSBuildSDKsPath", "MSBuildExtensionsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly"];

    /// <param name="filter">A dotnet test --filter expression. Empty runs everything.</param>
    /// <param name="limit">For the build and the tests together.</param>
    /// <param name="resultsFolder">An empty folder for this run only, so that old results can't be taken for new ones.</param>
    public static async Task<TestRun> RunAsync(string projectPath, string filter, TimeSpan limit, string resultsFolder,
        CancellationToken cancellationToken) {

      var folder = Path.GetDirectoryName(projectPath)!;
      var project = Path.GetFileName(projectPath);
      var output = new StringBuilder();
      var clock = Stopwatch.StartNew();
      using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      timer.CancelAfter(limit);

      int? exitCode = null;
      try {
        exitCode = await Dotnet(folder, output, timer.Token, "build", project, "-nologo");
        if (exitCode != 0) return Done(AItemType.TestSuiteBuildFailed, Results.None, BuildErrors(output));

        exitCode = null;
        List<string> arguments = ["test", project, "--no-build", "--logger", "trx", "--results-directory", resultsFolder];
        if (filter.Length > 0) arguments.AddRange(["--filter", filter]);
        exitCode = await Dotnet(folder, output, timer.Token, [.. arguments]);

        var results = Results.Read(resultsFolder);
        if (exitCode == 0 && results.Passed + results.Failed > 0) return Done(AItemType.TestSuitePassed, results, results.Failures);
        // dotnet calls it a success when a filter matches nothing. Nothing was tested, so it shouldn't look like a pass.
        return Done(AItemType.TestSuiteFailed, results, results.Failures.Count > 0 ? results.Failures
          : [results.Passed + results.Failed == 0 ? "No tests were run. Check the filter, and the output." : "No test failed, but the run did. See the output."]);
      } catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) {
        exitCode = null;
        var results = Results.Read(resultsFolder);                 // usually nothing yet
        return Done(AItemType.TestSuiteTimeOut, results, [$"Stopped after {limit.TotalSeconds:0} seconds.", .. results.Failures]);
      } catch (Win32Exception ex) {
        return Done(AItemType.TestSuiteBuildFailed, Results.None, [$"dotnet could not be started. Is the SDK installed and on the PATH? {ex.Message}"]);
      }

      TestRun Done(AItemType status, Results results, IReadOnlyList<string> problems) =>
        new(status, exitCode, results.Passed, results.Failed, results.Skipped, clock.Elapsed, problems, TextOf(output));
    }

    // Collected line by line, so a run that is stopped still leaves its output.
    private static async Task<int> Dotnet(string folder, StringBuilder output, CancellationToken cancellationToken, params string[] arguments) {
      var start = new ProcessStartInfo("dotnet", [.. arguments, "--disable-build-servers"]) {
        WorkingDirectory = folder,
        // Input too: FootholdMcp's own is what its client talks to it through.
        RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        UseShellExecute = false, CreateNoWindow = true
      };
      foreach (var name in Inherited) start.Environment.Remove(name);
      start.Environment["MSBUILDNODEREUSE"] = "0";                 // or its nodes stay, and keep the output open
      start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
      start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";          // BuildErrors reads it

      Add(output, $"> dotnet {string.Join(' ', start.ArgumentList)}");
      using var process = new Process { StartInfo = start };
      process.OutputDataReceived += (_, e) => { if (e.Data != null) Add(output, e.Data); };
      process.ErrorDataReceived += (_, e) => { if (e.Data != null) Add(output, e.Data); };
      process.Start();
      process.StandardInput.Close();
      process.BeginOutputReadLine();
      process.BeginErrorReadLine();
      try {
        await process.WaitForExitAsync(cancellationToken);
      } catch (OperationCanceledException) {
        Kill(process);
        throw;
      }
      return process.ExitCode;
    }

    private static void Kill(Process process) {
      try {
        if (!process.HasExited) process.Kill(entireProcessTree: true);
      } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException) {
        // It ended by itself in between.
      }
    }

    private static void Add(StringBuilder output, string line) {
      lock (output) output.AppendLine(line);
    }

    // The end is the part that says how it went.
    private static string TextOf(StringBuilder output) {
      lock (output) {
        return output.Length <= MaxOutputChars ? output.ToString()
          : $"(The first {output.Length - MaxOutputChars} characters were left out.){Environment.NewLine}"
            + output.ToString(output.Length - MaxOutputChars, MaxOutputChars);
      }
    }

    // MSBuild prints each one twice: when it happens, and in the summary.
    private static List<string> BuildErrors(StringBuilder output) {
      var errors = TextOf(output).Split('\n').Select(l => l.Trim())
        .Where(l => l.Contains(": error ", StringComparison.Ordinal) || l.Contains(" error : ", StringComparison.Ordinal))
        .Distinct().Take(MaxBuildErrors).ToList();
      return errors.Count > 0 ? errors : ["The build failed without naming an error. See the output."];
    }

    /// <summary>What the trx files in a folder say. A solution leaves one for each of its test projects.</summary>
    internal sealed record Results(int Passed, int Failed, int Skipped, IReadOnlyList<string> Failures) {
      public static readonly Results None = new(0, 0, 0, []);

      public static Results Read(string folder) {
        var all = None;
        if (!Directory.Exists(folder)) return all;
        foreach (var file in Directory.EnumerateFiles(folder, "*.trx", SearchOption.AllDirectories).Order()) {
          try {
            var one = Parse(XDocument.Load(file));
            all = new Results(all.Passed + one.Passed, all.Failed + one.Failed, all.Skipped + one.Skipped, [.. all.Failures, .. one.Failures]);
          } catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException) {
            // Half written, because the run was stopped.
          }
        }
        return all;
      }

      internal static Results Parse(XDocument trx) {
        var counters = Named(trx, "Counters").FirstOrDefault();
        int Count(string name) => int.TryParse(counters?.Attribute(name)?.Value, out var count) ? count : 0;

        var classes = Named(trx, "UnitTest").Where(t => t.Attribute("id") != null)
          .GroupBy(t => t.Attribute("id")!.Value)
          .ToDictionary(g => g.Key, g => Named(g.First(), "TestMethod").FirstOrDefault()?.Attribute("className")?.Value ?? "");
        // A test with data rows has a result of its own around theirs. Only the rows say what went wrong.
        var failures = Named(trx, "UnitTestResult")
          .Where(r => r.Attribute("outcome")?.Value is "Failed" or "Error" or "Timeout" or "Aborted" && !Named(r, "InnerResults").Any())
          .Select(r => Describe(r, classes.GetValueOrDefault(r.Attribute("testId")?.Value ?? "", "")))
          .ToList();
        // The notExecuted counter stays 0 for skipped tests.
        return new Results(Count("passed"), Count("failed") + Count("error") + Count("timeout") + Count("aborted"),
          Math.Max(Count("total") - Count("executed"), 0), failures);
      }

      private static string Describe(XElement result, string className) {
        var name = result.Attribute("testName")?.Value ?? "";
        var type = className.Split(',')[0].Split('.')[^1];
        if (type.Length > 0 && !name.Contains(type + ".", StringComparison.Ordinal)) name = $"{type}.{name}";
        var message = Named(result, "Message").FirstOrDefault()?.Value.Trim() ?? "";
        // The first frame with a file is the line in the test or in our code.
        var at = Named(result, "StackTrace").FirstOrDefault()?.Value.Split('\n').Select(l => l.Trim())
          .FirstOrDefault(l => l.Contains(":line ", StringComparison.Ordinal));
        return $"{name}: {message}{(at == null ? "" : $"{Environment.NewLine}    {at}")}";
      }

      private static IEnumerable<XElement> Named(XContainer from, string name) => from.Descendants().Where(e => e.Name.LocalName == name);
    }
  }
}
