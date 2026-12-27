using Foothold.Core.Enums;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Projects;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Foothold.Tests.Support {

  /// <summary>A real temp folder registered as a project folder on this machine. Deleted on dispose.</summary>
  public sealed class TempProject : IDisposable {
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "FootholdTests", Guid.NewGuid().ToString("N"));
    public int ProjectId { get; private set; }

    public static async Task<TempProject> Create() {
      var project = new TempProject();
      Directory.CreateDirectory(project.Root);
      var machineId = TestHost.Session.MachineId;
      var item = await TestHost.Send(new CreateItemCommand(machineId, (int)AItemType.ProjectFolderModel,
        Path.GetFileName(project.Root), project.Root, null, machineId));
      project.ProjectId = item!.Id;
      return project;
    }

    public string Full(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    public void Write(string relative, string text, Encoding? encoding = null) {
      Directory.CreateDirectory(Path.GetDirectoryName(Full(relative))!);
      File.WriteAllText(Full(relative), text, encoding ?? new UTF8Encoding(false));
    }

    public Task Scan() => TestHost.Send(new ScanProjectFolderCommand(ProjectId));

    /// <summary>Writes the file, scans, and returns its item id.</summary>
    public async Task<int> Add(string relative, string text, Encoding? encoding = null) {
      Write(relative, text, encoding);
      await Scan();
      return await IdOf(relative);
    }

    public async Task<int> IdOf(string relative) {
      var path = Full(relative);
      var item = await TestHost.Query(db =>
        db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.FilePath == path && !i.IsArchived));
      return item?.Id ?? throw new InvalidOperationException($"{relative} was not scanned.");
    }

    public void Dispose() {
      if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
    }
  }
}
