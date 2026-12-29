using Foothold.Core.Service;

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
  }
}
