using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Gateways;
using Foothold.Core.Handlers.Items;
using Foothold.Core.Handlers.Patterns;
using Foothold.Core.Handlers.Projects;
using Foothold.Core.Handlers.Repos;
using Foothold.Core.Handlers.Surveys;
using Foothold.Core.Handlers.Testing;
using Foothold.Core.Handlers.Todos;
using Foothold.Core.Service;
using FootholdApp.Extensions;
using FootholdApp.Models;
using MediatR;

namespace FootholdApp.Components {

  /// <summary>
  /// The tree's right-click menu. Every entry is one On(...) line in the constructor: its text, the items it is for
  /// and what it does. The menu is built from those when it opens, so there is nothing to hide, and errors are
  /// handled here once.
  /// </summary>
  public sealed class ItemMenu {
    private sealed record Entry(int Group, string Text, Func<ItemNode, bool> Fits, Func<ItemNode, Task> Run);

    private static readonly Dictionary<AItemType, string> Labels = new() {
      [AItemType.DeskModel] = "desk",
      [AItemType.TodoModel] = "todo",
      [AItemType.WorkGroupModel] = "work group",
      [AItemType.DeskRoleModel] = "desk role",
      [AItemType.TeamMemberModel] = "team member",
      [AItemType.TeamModel] = "team",
      [AItemType.GitHubCredentialModel] = "GitHub credential",
      [AItemType.PresModelClaudeModel] = "Claude model"
    };

    private readonly TreeView _tv;
    private readonly ItemTreeSync _tree;
    private readonly Action<string> _log;
    private readonly ContextMenuStrip _strip = new();
    private readonly List<Entry> _entries = [];
    private TreeNode? _clicked;

    public ItemMenu(TreeView tv, ItemTreeSync tree, Action<string> log) {
      _tv = tv;
      _tree = tree;
      _log = log;

      // Groups are separated by a line. Within one, entries keep this order.
      foreach (var (type, label) in Labels)
        On(1, $"Add {label}...", n => TypeOf(n).AddableTypes().Contains(type), n => AddChildAsync(n, type, label));
      On(1, "Add file...", HoldsFiles, AddFileAsync);
      On(1, "Add folder...", HoldsFiles, AddFolderAsync);
      On(1, "Add project folder...", n => TypeOf(n) is AItemType.OrganizationModel or AItemType.MachineModel, AddProjectFolderAsync);

      On(1, "Add test suite...", HoldsFiles, AddTestSuiteAsync);
      On(1, "Add repo...", HoldsFiles, AddRepoAsync);
      On(1, "Add survey...", HoldsFiles, AddSurveyAsync);
      On(1, "Add choice question...", n => IsSurvey(n, AItemType.SurveyDraftState), n => AddQuestionAsync(n, AItemType.QuestionSingleChoice));
      On(1, "Add open question...", n => IsSurvey(n, AItemType.SurveyDraftState), n => AddQuestionAsync(n, AItemType.QuestionOpenEnded));
      On(1, "Add option...", TakesOptions, AddOptionAsync);
      On(1, "Add pattern...", n => HoldsFiles(n) || TypeOf(n) == AItemType.OrganizationModel, AddPatternAsync);
      On(1, "Add dimension...", n => TypeOf(n) == AItemType.PatternModel, AddDimensionAsync);
      On(1, "Add option...", n => TypeOf(n) == AItemType.PatternDimensionModel, AddPatternOptionAsync);

      On(2, "Get next draw", n => TypeOf(n) == AItemType.PatternModel, NextDrawAsync);

      On(2, "Open survey", n => IsSurvey(n, AItemType.SurveyDraftState) || IsSurvey(n, AItemType.SurveyClosedState), OpenSurveyAsync);
      On(2, "Close survey...", n => IsSurvey(n, AItemType.SurveyOpenState), CloseSurveyAsync);

      On(2, "Clone", n => TypeOf(n) == AItemType.GithubRepoModel && !HasRepoOnDisk(n), n => GitAsync("Cloning", n, new CloneRepoCommand(n.Item!.Id)));
      On(2, "Refresh git status", n => TypeOf(n) == AItemType.GithubRepoModel && HasRepoOnDisk(n),
        n => GitAsync("Reading", n, new RefreshRepoCommand(n.Item!.Id)));
      On(2, "Check out", n => TypeOf(n) == AItemType.GithubRepoBranchModel, n => GitAsync("Checking out", n, new CheckoutBranchCommand(n.Item!.Id)));
      On(2, "Run tests", n => TypeOf(n) == AItemType.TestSuiteModel, RunTestsAsync);
      On(2, "Duplicate...", n => TypeOf(n).CanBeDuplicated(ParentTypeOf(n)), DuplicateAsync);
      On(2, "Refresh", _ => true, _tree.ReloadAsync);
      On(2, "Sync models", n => GatewayKind.Of(n.Item!.ItemTypeId) != null, SyncModelsAsync);

      On(3, "Remove completed todos", n => TypeOf(n) == AItemType.DeskModel, n => ClearDeskAsync(n, onlyCompleted: true));
      On(3, "Empty desk...", n => TypeOf(n) is AItemType.DeskModel or AItemType.DeskLogModel, n => ClearDeskAsync(n, onlyCompleted: false));
      On(3, "Delete file...", n => TypeOf(n) == AItemType.RelativeFileModel,
        n => RemoveAsync(n, "Move this file to the recycle bin?"));
      On(3, "Delete folder...", n => TypeOf(n) == AItemType.RelativeFolderModel,
        n => RemoveAsync(n, "Move this folder and everything in it to the recycle bin?"));
      On(3, "Remove project...", n => TypeOf(n) == AItemType.ProjectFolderModel,
        n => RemoveAsync(n, "Take this project out of Foothold? Its files stay where they are."));
      On(3, "Archive...", n => CanArchive(n),
        n => RemoveAsync(n, "Archive this item and everything below it?"));

      _tv.MouseDown += (_, e) => {
        if (e.Button != MouseButtons.Right) return;
        _clicked = _tv.GetNodeAt(e.Location);
        if (_clicked != null) _tv.SelectedNode = _clicked;       // a tree doesn't do this by itself
      };
      _strip.Opening += Strip_Opening;
      _tv.ContextMenuStrip = _strip;
    }

    private void On(int group, string text, Func<ItemNode, bool> fits, Func<ItemNode, Task> run) =>
      _entries.Add(new Entry(group, text, fits, run));

    private void Strip_Opening(object? sender, System.ComponentModel.CancelEventArgs e) {
      var clicked = _clicked;
      _clicked = null;                                           // the menu key opens it without a click
      _strip.Items.Clear();
      // The selection doesn't follow the click when the user chose to stay with unsaved edits.
      if (_tv.SelectedNode is not ItemNode { Item: not null } node || (clicked != null && !ReferenceEquals(clicked, node))) {
        e.Cancel = true;
        return;
      }
      foreach (var group in _entries.Where(x => x.Fits(node)).GroupBy(x => x.Group).OrderBy(g => g.Key)) {
        if (_strip.Items.Count > 0) _strip.Items.Add(new ToolStripSeparator());
        foreach (var entry in group) _strip.Items.Add(entry.Text, null, async (_, _) => await RunAsync(entry, node));
      }
      e.Cancel = _strip.Items.Count == 0;                        // it starts out cancelled when the menu was empty before
    }

    private async Task RunAsync(Entry entry, ItemNode node) {
      var title = entry.Text.TrimEnd('.');
      try {
        await entry.Run(node);
      } catch (Exception ex) {
        _log($"{title} failed for item {node.Item?.Id}: {ex.Message}");
        MessageBox.Show(_tv.FindForm(), ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
      }
    }

    #region Which items
    private static AItemType TypeOf(ItemNode node) => (AItemType)node.Item!.ItemTypeId;

    private static bool HoldsFiles(ItemNode node) => TypeOf(node) is AItemType.ProjectFolderModel or AItemType.RelativeFolderModel;

    private static bool HasRepoOnDisk(ItemNode node) => GitFolder.IsRoot((node.Parent as ItemNode)?.Item?.FilePath);

    private static bool IsSurvey(ItemNode? node, AItemType status) =>
      node?.Item is { ItemTypeId: (int)AItemType.SurveyModel } survey && survey.PropInt(Cx.ItStatus) == (int)status;

    private static bool TakesOptions(ItemNode node) => TypeOf(node) == AItemType.QuestionModel
      && node.Item!.PropInt(Cx.ItType) == (int)AItemType.QuestionSingleChoice && IsSurvey(node.Parent as ItemNode, AItemType.SurveyDraftState);

    private static bool CanArchive(ItemNode node) {
      var type = TypeOf(node);
      return !type.IsOnDisk() && type != AItemType.ProjectFolderModel && type.CanBeRemoved(ParentTypeOf(node));
    }

    private static AItemType? ParentTypeOf(ItemNode node) => (AItemType?)(node.Parent as ItemNode)?.Item?.ItemTypeId;
    #endregion

    #region What they do
    private async Task AddChildAsync(ItemNode node, AItemType type, string label) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add {label} to {node.Item!.Name}") is not { } name) return;
      var item = await AppExts.Send(new AddChildItemCommand(node.Item.Id, type, name));
      await ShowChildAsync(node, item.Id);
    }

    private async Task DuplicateAsync(ItemNode node) {
      if (node.Parent is not ItemNode parent) return;
      if (NamePrompt.Ask(_tv.FindForm(), $"Duplicate {node.Item!.Name}", node.Item.Name) is not { } name) return;
      await ShowChildAsync(parent, await AppExts.Send(new DuplicateItemCommand(node.Item.Id, name)));
    }

    private async Task AddFileAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add file to {node.Item!.Name}") is not { } name) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddFileCommand(node.Item.Id, name, ""))).Id);
    }

    private async Task AddFolderAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add folder to {node.Item!.Name}") is not { } name) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddFolderCommand(node.Item.Id, name))).Id);
    }

    private async Task AddProjectFolderAsync(ItemNode node) {
      using var dialog = new FolderBrowserDialog { Description = "Project folder", UseDescriptionForTitle = true };
      if (dialog.ShowDialog(_tv.FindForm()) != DialogResult.OK) return;
      var item = await AppExts.Send(new AddProjectFolderCommand(dialog.SelectedPath));
      _log($"Added project folder {item.Id} {item.FilePath}");
    }

    private async Task AddTestSuiteAsync(ItemNode node) {
      using var dialog = new OpenFileDialog {
        Title = "The project or solution to test", InitialDirectory = node.Item!.FilePath ?? "",
        Filter = $"Projects and solutions|{string.Join(";", AddTestSuiteCommandHandler.Extensions.Select(e => "*" + e))}"
      };
      if (dialog.ShowDialog(_tv.FindForm()) != DialogResult.OK) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddTestSuiteCommand(node.Item.Id, dialog.FileName))).Id);
    }

    private async Task AddRepoAsync(ItemNode node) {
      string? url = null;
      if (!GitFolder.IsRoot(node.Item!.FilePath)) {
        url = NamePrompt.Ask(_tv.FindForm(), "Address of the repo to clone here, https://...");
        if (url == null) return;
      }
      var folderId = node.Item.Id;
      await ShowChildAsync(node, await Task.Run(() => AppExts.Send(new AddRepoCommand(folderId, url))));
      if (url != null) _log($"Repo added. For a private one, set {Cx.ItGithubCreds} on its Properties tab. Then right-click it and choose Clone.");
    }

    private async Task AddSurveyAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add survey to {node.Item!.Name}") is not { } name) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddSurveyCommand(node.Item.Id, name))).Id);
    }

    // Numbers and codes are filled in. Those, and whether it is required, can be changed on the Properties tab.
    private async Task AddQuestionAsync(ItemNode node, AItemType type) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Question for {node.Item!.Name}") is not { } text) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddQuestionCommand(node.Item.Id, "", (int)type, text, Required: true))).Id);
    }

    // Stays on the question, because the next option usually follows.
    private async Task AddOptionAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Option for {node.Item!.Name}") is not { } text) return;
      await AppExts.Send(new AddQuestionOptionCommand(node.Item.Id, "", text));
      await _tree.ReloadAsync(node);
    }

    private async Task OpenSurveyAsync(ItemNode node) {
      var survey = await AppExts.Send(new OpenSurveyCommand(node.Item!.Id));
      _log($"{survey.Name} is open, with {survey.Questions} questions.");
    }

    private async Task CloseSurveyAsync(ItemNode node) {
      var answer = MessageBox.Show(_tv.FindForm(), "Close this survey? Submissions that aren't finished are marked abandoned.", node.Item!.Name,
        MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
      if (answer != DialogResult.OK) return;
      var survey = await AppExts.Send(new CloseSurveyCommand(node.Item.Id));
      _log($"{survey.Name} is closed, with {survey.Submissions} submissions, {survey.Abandoned} of them abandoned.");
    }

    private async Task AddPatternAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add pattern to {node.Item!.Name}") is not { } name) return;
      await ShowChildAsync(node, (await AppExts.Send(new AddPatternCommand(node.Item.Id, name))).Id);
    }

    // Stays on the pattern, because the next dimension usually follows. Cancelling the options adds nothing.
    private async Task AddDimensionAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Add dimension to {node.Item!.Name}") is not { } name) return;
      if (NamePrompt.Ask(_tv.FindForm(), $"Options of {name}, with commas between them") is not { } options) return;
      var dimension = await AppExts.Send(new AddPatDimensionCommand(node.Item.Id, name, options));
      _log($"{dimension.Name}: {string.Join(" | ", dimension.Options ?? [])}");
      await _tree.ReloadAsync(node);
    }

    private async Task AddPatternOptionAsync(ItemNode node) {
      if (NamePrompt.Ask(_tv.FindForm(), $"Option for {node.Item!.Name}") is not { } text) return;
      await AppExts.Send(new AddPatDimOptionCommand(node.Item.Id, text));
      await _tree.ReloadAsync(node);
    }

    private async Task NextDrawAsync(ItemNode node) {
      var draw = await AppExts.Send(new GetNextDrawCommand(node.Item!.Id));
      _log($"{draw.Name} of {draw.Pattern}: {string.Join(", ", draw.Values.Select(v => $"{v.Key} = {v.Value}"))}");
      await ShowChildAsync(node, draw.DrawId);
    }

    // Git works on the thread it is called from, so not on the form's.
    private async Task GitAsync(string doing, ItemNode node, IRequest<RepoStatusDto> request) {
      _log($"{doing} {node.Item!.Name}...");
      var repo = await Task.Run(() => AppExts.Send(request));
      _log($"{repo.Name} is on {(repo.Branch.Length > 0 ? repo.Branch : "no branch")} at {(repo.Commit.Length > 7 ? repo.Commit[..7] : "no commit")}: " +
        $"{repo.Changed} changed, {repo.Untracked} untracked, {repo.Branches} branches.");
    }

    // Can take a minute, and the app stays usable. The result is in the tree from the start, so nothing gets selected here.
    private async Task RunTestsAsync(ItemNode node) {
      var suiteId = node.Item!.Id;
      _log($"Running the tests of {node.Item.Name}...");
      var run = await Task.Run(() => AppExts.Send(new RunTestsCommand(suiteId)));
      _log($"{run.Suite}: {run.Summary} in {run.Duration}. See item {run.TestResultId}.");
    }

    private async Task SyncModelsAsync(ItemNode node) {
      var name = node.Item!.Name;
      _log($"Listing the models of {name}...");
      var result = await AppExts.Send(new SyncGatewayModelsCommand(node.Item.Id));
      _log($"{name} has {result.Total} models: {result.Added} new, {result.Returned} back, {result.Archived} gone.");
      await _tree.ReloadAsync(node);
    }

    private async Task RemoveAsync(ItemNode node, string question) {
      var name = node.Item!.Name;
      var answer = MessageBox.Show(_tv.FindForm(), $"{question}\n\n{node.Item.FilePath ?? name}", name,
        MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
      if (answer != DialogResult.OK) return;
      var count = await AppExts.Send(new RemoveItemCommand(node.Item.Id));
      _tree.RemoveItem(node.Item.Id);
      _log($"Removed {name}{(count > 1 ? $" and {count - 1} below it" : "")}.");
    }

    private async Task ClearDeskAsync(ItemNode node, bool onlyCompleted) {
      var name = node.Item!.Name;
      if (!onlyCompleted) {
        var answer = MessageBox.Show(_tv.FindForm(), "Archive every todo on this desk, finished or not? One that is being worked on stays.", name,
          MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.OK) return;
      }
      var result = await AppExts.Send(new ClearDeskCommand(node.Item.Id, onlyCompleted));
      var working = result.Working > 0 ? $" {result.Working} in progress stayed." : "";
      _log($"Archived {result.Archived} {(onlyCompleted ? "completed " : "")}todos of {name}.{working}");
      if (result.Archived > 0) await _tree.ReloadAsync(node);
    }

    private async Task ShowChildAsync(ItemNode parent, int itemId) {
      await _tree.ExpandAsync(parent, fresh: true);
      if (_tree.FindChild(parent, itemId) is { } child) _tv.SelectedNode = child;
    }
    #endregion
  }
}
