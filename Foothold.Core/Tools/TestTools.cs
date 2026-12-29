using Foothold.Core.Entities;
using Foothold.Core.Service;
using MCPSharp;
using System.ComponentModel;

namespace Foothold.Core.Tools {

  /// <summary>Running tests. Adding a suite is the owner's, in the app.</summary>
  public class TestTools {
    private static ISummaryToolsHandler GetTools() => DiBridgeService.GetService<ISummaryToolsHandler>();

    [McpTool(CmdExts.CmdRunTests, CmdExts.CmdRunTestsDesc)]
    public static async Task<string> RunTests(
      [Description("Item id of the test suite to run")] int testSuiteId
    ) => await GetTools().RunTests(testSuiteId);
  }
}
