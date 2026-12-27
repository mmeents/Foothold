using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Items;
using Foothold.Tests.Support;

namespace Foothold.Tests {

  /// <summary>
  /// Adding an item type means touching several files, and forgetting one compiles fine.
  /// Each test here loops over everything, so a new entry is covered the moment it is added.
  /// </summary>
  [TestClass]
  public sealed class WiringTests {

    // Types that fall through ParentType()'s default arm and so get seeded as their own parent.
    // Fixing one changes the seed data, so it needs a migration. Remove it from this list when you do.
    private static readonly AItemType[] KnownWithoutParent = [
    ];

    [TestMethod]
    public void EveryItemType_HasAParentType() {
      var orphans = Enum.GetValues<AItemType>().Where(t => t.ParentType() == t).ToList();

      var added = orphans.Except(KnownWithoutParent).ToList();
      Assert.AreEqual(0, added.Count, "Add these to ParentType(): " + string.Join(", ", added));

      var done = KnownWithoutParent.Except(orphans).ToList();
      Assert.AreEqual(0, done.Count, "Now fixed, remove from KnownWithoutParent: " + string.Join(", ", done));
    }

    /// <summary>Creates one item of every type that has default properties and checks they all arrive with their values.</summary>
    [TestMethod]
    public async Task EveryItemType_IsCreatedWithItsDefaultProperties() {
      var problems = new List<string>();
      var bench = await TestHost.Send(new CreateItemCommand(
        TestHost.Session.OrganizationId, (int)AItemType.RelativeFolderModel, "Type Bench", null, null));
      Assert.IsNotNull(bench);

      foreach (var (type, defaults) in ItemPropertyDefaultsExt.DefaultProps) {
        // There is one organization per database, and a new session takes the first it finds.
        if (type == AItemType.OrganizationModel) continue;

        var created = await TestHost.Send(new CreateItemCommand(bench.Id, (int)type, type.ToString(), null, null));
        if (created == null) {
          problems.Add($"{type}: not created");
          continue;
        }

        var item = await TestHost.Load(created.Id);
        foreach (var expected in defaults) {
          var actual = item.Properties.FirstOrDefault(p => p.Name == expected.Key);
          if (actual == null) {
            problems.Add($"{type}.{expected.Key}: missing");
          } else if ((actual.Value ?? "") != expected.DefaultValue) {
            problems.Add($"{type}.{expected.Key}: expected '{expected.DefaultValue}', got '{actual.Value}'");
          }
        }
      }

      Assert.AreEqual(0, problems.Count, string.Join(Environment.NewLine, problems));
    }
  }
}
