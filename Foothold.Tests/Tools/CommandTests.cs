using Foothold.Core.Entities;
using Foothold.Core.Tools;

namespace Foothold.Tests.Tools {

  /// <summary>A desk role stores ACmd ids, so a command without a tool is one a desk can be given and never use.</summary>
  [TestClass]
  public sealed class CommandTests {

    [TestMethod]
    public void EveryCommand_HasAToolAndEveryToolACommand() {
      // Every class in the Tools folder, so a new one is covered as soon as it is added.
      var tools = typeof(SummaryTools).Assembly.GetTypes().SelectMany(t => t.GetMethods())
        .SelectMany(m => m.CustomAttributes)
        .Where(a => a.AttributeType.Name == "McpToolAttribute")
        .Select(a => (string)a.ConstructorArguments[0].Value!).ToList();
      var commands = Enum.GetValues<ACmd>().Select(c => c.McpCode()).ToList();

      var noTool = commands.Except(tools).ToList();
      Assert.AreEqual(0, noTool.Count, "In ACmd but no tool: " + string.Join(", ", noTool));
      var noCommand = tools.Except(commands).ToList();
      Assert.AreEqual(0, noCommand.Count, "Tool but not in ACmd: " + string.Join(", ", noCommand));
    }

    [TestMethod]
    public void EveryCommand_IsDescribed() {
      foreach (var c in Enum.GetValues<ACmd>()) {
        Assert.IsFalse(string.IsNullOrWhiteSpace(c.Described()) || c.Described().StartsWith("No description"), $"{c} has no description.");
        Assert.IsTrue(c.Described().Length <= 500, $"{c}: the column holds 500 characters.");
      }
    }
  }
}
