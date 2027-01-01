using Foothold.Core.Constants;
using Foothold.Core.Service;
using System.Text.Json;

namespace Foothold.Tests.Service {

  /// <summary>Reading what the gateways answer, without asking them.</summary>
  [TestClass]
  public sealed class GatewayServiceTests {

    [TestMethod]
    public void Grok_ReadsTheListAndSkipsTheTalk() {
      var models = GrokGateway.ParseModels("You are logged in.\r\n\r\nAvailable models:\r\n  * grok-one (default)\r\n  - grok-two\r\n  -\r\n");
      CollectionAssert.AreEqual(new[] { "grok-one", "grok-two" }, models.Select(m => m.Key).ToArray());
    }

    [TestMethod]
    public void LmStudio_TakesLanguageModelsOnly() {
      var models = LmStudioGateway.ParseModels("""
        {"models":[
          {"type":"llm","key":"maker/one","display_name":"One","max_context_length":4096},
          {"type":"embedding","key":"maker/embed","display_name":"Embed"},
          {"type":"llm","key":"maker/two","display_name":null}
        ]}
        """);
      CollectionAssert.AreEqual(new[] { "maker/one", "maker/two" }, models.Select(m => m.Key).ToArray());
      CollectionAssert.AreEqual(new[] { "One", "maker/two" }, models.Select(m => m.Name).ToArray());
      StringAssert.Contains(models[0].Details, "4096");
    }

    [TestMethod]
    public void LmStudio_AsksForTheToolsAndReadsTheAnswer() {
      using var body = JsonDocument.Parse(LmStudioGateway.ChatBody("maker/one", 4096, "Check in with \"5\"."));
      var root = body.RootElement;
      Assert.AreEqual("Check in with \"5\".", root.GetProperty("input").GetString());
      Assert.AreEqual(4096, root.GetProperty("context_length").GetInt32());
      Assert.AreEqual("plugin", root.GetProperty("integrations")[0].GetProperty("type").GetString());
      Assert.AreEqual(Cx.McpToolName, root.GetProperty("integrations")[0].GetProperty("id").GetString());
      Assert.IsFalse(LmStudioGateway.ChatBody("maker/one", 0, "x").Contains("context_length"));

      Assert.AreEqual("Done.", LmStudioGateway.ParseAnswer("""
        {"output":[{"type":"reasoning","content":"Hm."},{"type":"tool_call","tool":"checkIn"},{"type":"message","content":"Done."}]}
        """));
    }

    /// <summary>The built-in tools work in any folder, so an agent with those isn't kept to its desk's role.</summary>
    [TestMethod]
    public void Claude_OnlyGetsFootholdsTools() {
      foreach (var skip in new[] { true, false }) {
        var arguments = ClaudeGateway.ChatArguments("some-model", "x.json", skip).ToList();
        Assert.AreEqual("", arguments[arguments.IndexOf("--tools") + 1]);
        Assert.IsTrue(arguments.Contains("--strict-mcp-config"));
        Assert.AreEqual($"mcp__{Cx.McpServerName}__*", arguments[arguments.IndexOf("--allowedTools") + 1]);
        Assert.AreEqual(skip, arguments.Contains("--dangerously-skip-permissions"));
      }
    }
  }
}
