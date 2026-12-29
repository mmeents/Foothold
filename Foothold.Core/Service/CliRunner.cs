using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Foothold.Core.Service {

  /// <summary>Runs an agent's command line tool without a window, and returns what it printed.</summary>
  public static class CliRunner {
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <param name="command">Found through PATH.</param>
    /// <param name="folder">Where it runs. The CLIs give a model the files around this, so never a project by accident.</param>
    /// <param name="input">Given on stdin. That has no length limit, and no quoting to go wrong.</param>
    /// <param name="limit">How long it may take, or null for as long as the caller waits.</param>
    public static async Task<string> RunAsync(string command, IEnumerable<string> arguments, string folder, string? input,
        TimeSpan? limit, CancellationToken cancellationToken) {

      var start = new ProcessStartInfo(command, arguments) {
        WorkingDirectory = folder,
        RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        StandardInputEncoding = Utf8, StandardOutputEncoding = Utf8, StandardErrorEncoding = Utf8,
        UseShellExecute = false, CreateNoWindow = true
      };
      using var process = new Process { StartInfo = start };
      try {
        process.Start();
      } catch (Win32Exception ex) {
        throw new InvalidOperationException($"'{command}' could not be started. Is it installed and on the PATH? {ex.Message}", ex);
      }

      using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      if (limit is { } time) timer.CancelAfter(time);
      try {
        var output = process.StandardOutput.ReadToEndAsync(timer.Token);      // both at once, or a full pipe blocks it
        var errors = process.StandardError.ReadToEndAsync(timer.Token);
        await GiveInput(process, input, timer.Token);
        await process.WaitForExitAsync(timer.Token);
        var (text, problem) = ((await output).Trim(), (await errors).Trim());
        if (process.ExitCode != 0)
          throw new InvalidOperationException($"{command} ended with code {process.ExitCode}: {(problem.Length > 0 ? problem : text)}");
        return text;
      } catch (OperationCanceledException) {
        Kill(process);
        if (cancellationToken.IsCancellationRequested) throw;
        throw new InvalidOperationException($"{command} didn't answer in time. Run it in a console to see whether it needs a login.");
      }
    }

    // Always closes it, or a login prompt would wait forever.
    private static async Task GiveInput(Process process, string? input, CancellationToken cancellationToken) {
      try {
        if (input != null) await process.StandardInput.WriteAsync(input.AsMemory(), cancellationToken);
        process.StandardInput.Close();
      } catch (IOException) {
        // It ended without reading. Its exit code and message say why.
      }
    }

    private static void Kill(Process process) {
      try {
        if (!process.HasExited) process.Kill(entireProcessTree: true);
      } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) {
        // It ended by itself in between.
      }
    }
  }
}
