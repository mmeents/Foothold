using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Foothold.Core.Service {

  /// <summary>xAI's Grok CLI, found through PATH.</summary>
  public sealed class GrokGateway : IGatewayService {
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public AItemType GatewayType => AItemType.PresenceGrokGatewayModel;
    public bool IsLive => true;

    public async Task<List<GatewayModel>> GetModelsAsync(Item gateway, CancellationToken cancellationToken) {
      var start = new ProcessStartInfo("grok", ["models"]) {
        WorkingDirectory = AppPathExt.GrokWorkingPath,
        RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        UseShellExecute = false, CreateNoWindow = true
      };
      using var process = new Process { StartInfo = start };
      try {
        process.Start();
      } catch (Win32Exception ex) {
        throw new InvalidOperationException($"The Grok CLI could not be started. Is it installed and on the PATH? {ex.Message}", ex);
      }

      using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      limit.CancelAfter(Patience);
      try {
        process.StandardInput.Close();                          // or a login prompt would wait forever
        var output = process.StandardOutput.ReadToEndAsync(limit.Token);      // both at once, or a full pipe blocks it
        var errors = process.StandardError.ReadToEndAsync(limit.Token);
        await process.WaitForExitAsync(limit.Token);
        if (process.ExitCode != 0)
          throw new InvalidOperationException($"grok models ended with code {process.ExitCode}: {(await errors).Trim()}");
        var text = await output;
        var models = ParseModels(text);
        // Never an empty list: a sync would take that to mean that every model is gone.
        return models.Count > 0 ? models : throw new InvalidOperationException($"grok models listed no models. It said: {text.Trim().Clip(300)}");
      } catch (OperationCanceledException) {
        Kill(process);
        if (cancellationToken.IsCancellationRequested) throw;
        throw new InvalidOperationException("grok models didn't answer in time. Run it in a console to see whether it needs a login.");
      }
    }

    /// <summary>One model a line, after a "-", or a "*" for the one marked (default). Other lines are talk.</summary>
    public static List<GatewayModel> ParseModels(string output) {
      const string mark = "(default)";
      var models = new List<GatewayModel>();
      foreach (var line in output.Split('\n').Select(l => l.Trim())) {
        if (!line.StartsWith('-') && !line.StartsWith('*')) continue;
        var name = line[1..].Trim();
        if (name.EndsWith(mark, StringComparison.OrdinalIgnoreCase)) name = name[..^mark.Length].Trim();
        if (name.Length > 0) models.Add(new GatewayModel(name, name));
      }
      return models;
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
