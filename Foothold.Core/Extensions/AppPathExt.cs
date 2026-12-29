using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Foothold.Core.Constants;

namespace Foothold.Core.Extensions {
  public static class AppPathExt {

    public static string CommonAppPath {
      get {
        string commonPath = Path.Combine( 
          Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), 
          Cx.AppName
        ).ResolvePath();

        if (!Directory.Exists(commonPath)) {
          Directory.CreateDirectory(commonPath);
        }
        return commonPath;
      }
    }

    public static string AppProjectsPath {
      get {
        string projectsPath = Path.Combine(CommonAppPath, "projects").ResolvePath();
        if (!Directory.Exists(projectsPath)) {
          Directory.CreateDirectory(projectsPath);
        }
        return projectsPath;
      }
    }

    public static string LogsAppPath {
      get {
        string logsPath = Path.Combine(CommonAppPath, "logs").ResolvePath();
        if (!Directory.Exists(logsPath)) {
          Directory.CreateDirectory(logsPath);
        }
        return logsPath;
      }
    }

    /// <summary>Where Claude Code runs. Empty apart from its .mcp.json, so it picks up no project and no CLAUDE.md.</summary>
    public static string ClaudeWorkingPath {
      get {
        string claudePath = Path.Combine(CommonAppPath, "claude").ResolvePath();
        if (!Directory.Exists(claudePath)) Directory.CreateDirectory(claudePath);
        return claudePath;
      }
    }

    /// <summary>Tells Claude Code how to start FootholdMcp. Written once, so changes made in it stay.</summary>
    public static string ClaudeMcpConfig {
      get {
        string filePath = Path.Combine(ClaudeWorkingPath, ".mcp.json");
        if (!File.Exists(filePath)) {
          var server = new { type = "stdio", command = Cx.McpExePath, args = new[] { $"--{Cx.McpStartupParamProviderKey}", "ClaudeCode" } };
          var config = new { mcpServers = new Dictionary<string, object> { [Cx.McpServerName] = server } };
          File.WriteAllText(filePath, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        }
        return filePath;
      }
    }

    /// <summary>Where the Grok CLI runs. Empty for the same reason. It keeps its MCP servers in its own settings.</summary>
    public static string GrokWorkingPath {
      get {
        string grokPath = Path.Combine(CommonAppPath, "grok").ResolvePath();        
        if (!Directory.Exists(grokPath)) Directory.CreateDirectory(grokPath);        
        return grokPath;
      }
    }

    public static string ExportPath {
      get {
        string exportPath = Path.Combine(CommonAppPath, "exports").ResolvePath();
        if (!Directory.Exists(exportPath)) {
          Directory.CreateDirectory(exportPath);
        }
        return exportPath;
      }
    }

    public static string KeysAppPath {
      get {
        string keysPath = Path.Combine(CommonAppPath, "keys").ResolvePath();
        if (!Directory.Exists(keysPath)) {
          Directory.CreateDirectory(keysPath);
        }
        return keysPath;
      }
    }  


  }
}
