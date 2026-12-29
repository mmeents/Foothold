using Foothold.Core;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Sessions;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

// The tests share one database and one session, so they run one at a time.
[assembly: DoNotParallelize]

namespace Foothold.Tests.Support {

  /// <summary>One item the first session created, as it was before any test ran.</summary>
  public sealed record FreshItem(int Id, AItemType Type, AItemType? ParentType, int Depth, int? MachineId);

  /// <summary>
  /// Builds the real Foothold.Core container against a throwaway SQL Server database, once per run.
  /// The database is dropped and rebuilt at the START of a run, so after a failure it is still there to inspect.
  /// </summary>
  [TestClass]
  public sealed class TestHost {
    private const string RequiredDbPrefix = "FootholdTest";
    public const string Provider = "Test";

    private static ServiceProvider? _services;
    private static List<IHostedService> _hosted = [];

    public static ServiceProvider Services =>
      _services ?? throw new InvalidOperationException("TestHost has not started.");

    public static IAppSessionService Session => Services.GetRequiredService<IAppSessionService>();

    /// <summary>What the first session built, walked from the org down.</summary>
    public static IReadOnlyList<FreshItem> FreshInstall { get; private set; } = [];

    /// <summary>Every row in Items at that point. More than FreshInstall means something was never attached.</summary>
    public static int FreshInstallItemCount { get; private set; }

    [AssemblyInitialize]
    public static async Task Start(TestContext context) {
      var configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .Build();

      // Validate, anything that touches the database: EnsureDeleted drops whatever this points at.
      RequireTestDatabase(configuration.GetConnectionString("DefaultConnection"));

      var services = new ServiceCollection();
      services.AddLogging();
      services.AddFootholdCore<FootholdDb>(configuration);
      services.RemoveAll<IGatewayService>();
      services.AddSingleton<IGatewayService>(FakeGateway.LmStudio);
      services.AddSingleton<IGatewayService>(FakeGateway.Grok);
      services.AddSingleton<IGatewayService, ClaudeGateway>();     // the real one: its list is in the code
      _services = services.BuildServiceProvider();

      using (var scope = Services.CreateScope()) {
        var db = scope.ServiceProvider.GetRequiredService<FootholdDb>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();     // also seeds the lookup tables (HasData)
      }

      // Runs the log writer, so MediatorLogs shows what the tests did.
      _hosted = Services.GetServices<IHostedService>().ToList();
      foreach (var service in _hosted) await service.StartAsync(CancellationToken.None);

      // The first session on an empty database creates the org, this machine and everything under it.
      await Send(new GetAppSessionCommand(Provider));
      await RecordFreshInstall();
    }

    [AssemblyCleanup]
    public static async Task Stop() {
      foreach (var service in Enumerable.Reverse(_hosted)) await service.StopAsync(CancellationToken.None);
      if (_services != null) await _services.DisposeAsync();
    }

    /// <summary>Sends in its own scope, the same way the app does.</summary>
    public static async Task<T> Send<T>(IRequest<T> request) {
      using var scope = Services.CreateScope();
      return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    /// <summary>Reads straight from the database, through its own context.</summary>
    public static async Task<T> Query<T>(Func<FootholdDb, Task<T>> query) {
      using var scope = Services.CreateScope();
      return await query(scope.ServiceProvider.GetRequiredService<FootholdDb>());
    }

    /// <summary>Loads one item, bypassing the item cache.</summary>
    public static async Task<ItemDto> Load(int itemId) =>
      await Query(db => db.GetItemDtoById(itemId))
        ?? throw new InvalidOperationException($"Item {itemId} not found.");

    private static async Task RecordFreshInstall() {
      var items = new List<FreshItem>();
      await Walk(Session.OrganizationId, null, 0);
      FreshInstall = items;
      FreshInstallItemCount = await Query(db => db.Items.CountAsync());

      async Task Walk(int itemId, AItemType? parentType, int depth) {
        var item = await Load(itemId);
        var type = (AItemType)item.ItemTypeId;
        items.Add(new FreshItem(item.Id, type, parentType, depth, item.MachineId));
        foreach (var child in item.Children.OrderBy(c => c.Rank)) await Walk(child.Id, type, depth + 1);
      }
    }

    private static void RequireTestDatabase(string? connectionString) {
      var name = new SqlConnectionStringBuilder(connectionString ?? "").InitialCatalog;
      if (!name.StartsWith(RequiredDbPrefix, StringComparison.OrdinalIgnoreCase)) {
        throw new InvalidOperationException(
          $"Refusing to run: the tests drop their database and '{name}' does not start with '{RequiredDbPrefix}'.");
      }
    }
  }
}
