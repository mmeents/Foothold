using Foothold.Core.Constants;
using Foothold.Core.Entities;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Changes;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Service;
using Foothold.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Tests.Handlers.Changes {

  [TestClass]
  public sealed class ChangeLogTests {
    private static int SessionId => TestHost.Session.SessionId;
    private TempProject _project = null!;

    [TestInitialize]
    public async Task CreateProject() => _project = await TempProject.Create();

    [TestCleanup]
    public void DeleteProject() => _project.Dispose();

    [TestMethod]
    public async Task AgentEdit_LogsBothWholeTexts() {
      var id = await _project.Add("a.txt", "one\r\ntwo\r\n");
      var hash = (await TestHost.Send(new GetItemQuery(id)))!.ContentHash;
      var result = await TestHost.Send(new ReplaceContentCommand(id, "two", "2"));

      var log = (await Logs(id)).Single();
      Assert.AreEqual("one\r\ntwo\r\n", ChangeText.Unpack(log.Before));     // as it was on disk, so a restore can be exact
      Assert.AreEqual("one\r\n2\r\n", ChangeText.Unpack(log.After));
      Assert.AreEqual((hash, result.ContentHash), (log.BeforeHash, log.AfterHash));
      Assert.AreEqual((ChangeLogExt.Content, (int)ACmd.CmdReplaceContent, SessionId), (log.Field, log.CommandId, log.SessionId));
      Assert.IsNull(log.ReviewedUtc);
    }

    [TestMethod]
    public async Task EditThatChangesNothing_IsNotLogged() {
      var id = await _project.Add("a.txt", "one\ntwo");
      await TestHost.Send(new ReplaceContentCommand(id, "two", "two"));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new ReplaceContentCommand(id, "three", "3")));
      await Assert.ThrowsAsync<InvalidOperationException>(() => TestHost.Send(new AppendItemContentCommand(id, "3", "badhash")));
      Assert.AreEqual(0, (await Logs(id)).Count);
    }

    /// <summary>No log, no edit: the file may only change after the old text is safe.</summary>
    [TestMethod]
    public async Task WhenLoggingFails_TheFileIsUntouched() {
      _project.Write("a.txt", "one");
      await Assert.ThrowsAsync<InvalidOperationException>(() => TextFileWriter.EditAsync(_project.Full("a.txt"), _ => "two",
        (_, _) => throw new InvalidOperationException("no database")));
      Assert.AreEqual("one", File.ReadAllText(_project.Full("a.txt")));
    }

    /// <summary>People make mistakes too, so what the owner saves waits for review like an agent's edit.</summary>
    [TestMethod]
    public async Task FormSave_LogsNameAndText() {
      var id = await _project.Add("a.txt", "one");
      await SaveFile(id, "b.txt", "two");
      var logs = await Logs(id);
      Assert.AreEqual("Name:a.txt>b.txt Content:one>two", Describe(logs));
      Assert.IsTrue(logs.All(l => l.CommandId == ChangeLogExt.FromApp && l.ReviewedUtc == null));
    }

    [TestMethod]
    public async Task ItemRow_LogsOnlyWhatChanged() {
      var item = (await TestHost.Send(new CreateItemCommand(_project.ProjectId, (int)AItemType.WorkGroupModel, "Group", null, "old")))!;
      await TestHost.Query(db => db.SaveItemRow(item.Id, SessionId, ChangeLogExt.FromApp, "Group", null, item.ItemTypeId, "new"));
      Assert.AreEqual("Content:old>new", Describe(await Logs(item.Id)));
      Assert.AreEqual("new", (await TestHost.Load(item.Id)).Content);
    }

    [TestMethod]
    public async Task Secrets_AreLoggedWithoutTheirValues() {
      var creds = (await TestHost.Send(new CreateItemCommand(_project.ProjectId, (int)AItemType.GitHubCredentialModel, "Creds", null, null)))!;
      await SaveProperty(Cx.ItGithubUser, "octocat");
      await SaveProperty(Cx.ItGithubPAT, "encrypted");
      var logs = await Logs(creds.Id);
      Assert.AreEqual("GithubUser:>octocat GithubPAT:>", Describe(logs));
      ExpectNoTrace(logs[1]);

      var env = await _project.Add(".env", "TOKEN=1");       // FileGuard's files count too, or the log would be a way around it
      await SaveFile(env, ".env", "TOKEN=2");
      ExpectNoTrace((await Logs(env)).Single());

      async Task SaveProperty(string name, string value) {
        var property = (await TestHost.Load(creds.Id)).Properties.Single(p => p.Name == name);
        await TestHost.Query(db => db.SavePropertyRow(property.Id, SessionId, ChangeLogExt.FromApp, value, null));
      }

      static void ExpectNoTrace(ChangeLog log) =>
        Assert.IsTrue(log is { Before: null, After: null, BeforeHash: null, AfterHash: null });
    }

    [TestMethod]
    public async Task Unreviewed_AreListedUntilReviewed() {
      var id = await _project.Add("a.txt", "one");
      var start = await TestHost.Send(new GetChangeMarkQuery());
      await TestHost.Send(new AppendItemContentCommand(id, "two"));
      await TestHost.Send(new AppendItemContentCommand(id, "three"));

      var mark = await TestHost.Send(new GetChangeMarkQuery());
      Assert.AreEqual(start.Count + 2, mark.Count);
      var mine = (await TestHost.Send(new GetUnreviewedChangesQuery())).Where(c => c.ItemId == id).ToList();
      Assert.AreEqual(2, mine.Count);
      Assert.AreEqual(mark.LastId, mine[0].Id);              // newest first
      Assert.AreEqual(("a.txt", "appendItemContent", TestHost.Provider, true),
        (mine[0].ItemName, mine[0].Tool, mine[0].Provider, mine[0].HasText));
      var text = await TestHost.Send(new GetChangeTextQuery(mine[1].Id));
      Assert.AreEqual("one", text!.Before);

      // The older one, so the highest id stays the same and only the count shows it.
      Assert.AreEqual(1, await TestHost.Send(new ReviewChangesCommand([mine[1].Id])));
      Assert.AreEqual(mark with { Count = mark.Count - 1 }, await TestHost.Send(new GetChangeMarkQuery()));
      Assert.AreEqual(0, await TestHost.Send(new ReviewChangesCommand([mine[1].Id])));
    }

    private static Task<Item> SaveFile(int id, string name, string text) =>
      TestHost.Query(db => db.SaveFileItem(id, TestHost.Session.MachineId, SessionId, name, text));

    private static Task<List<ChangeLog>> Logs(int itemId) =>
      TestHost.Query(db => db.ChangeLogs.AsNoTracking().Where(c => c.ItemId == itemId).OrderBy(c => c.Id).ToListAsync());

    private static string Describe(List<ChangeLog> logs) =>
      string.Join(" ", logs.Select(l => $"{l.Field}:{ChangeText.Unpack(l.Before)}>{ChangeText.Unpack(l.After)}"));
  }
}
