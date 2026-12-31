using MCPSharp;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Foothold.Core.Constants;
using Foothold.Core.Handlers.Sessions;
using Foothold.Core.Tools;

namespace Foothold.Core.Service {
  public class FootholdMcpHostedService(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    IServiceProvider serviceProvider,
    IAppSessionService appSessionService,
    IHostApplicationLifetime lifetime,
    ILogger<FootholdMcpHostedService> logger) : BackgroundService 
  {
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly IAppSessionService _appSessionService = appSessionService;
    private readonly ILogger<FootholdMcpHostedService> _logger = logger;
    private readonly IConfiguration _configuration = configuration;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IHostApplicationLifetime _lifetime = lifetime;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
      await Task.Delay(1500, stoppingToken);
      _logger.LogInformation($"🚀 {Cx.McpAppName}, {Cx.AppVersion} Server starting");
      DiBridgeService.Initialize(_serviceProvider);
      MCPServer.Register<SummaryTools>();
      MCPServer.Register<TodoTools>();
      MCPServer.Register<TestTools>();
      MCPServer.Register<SurveyTools>();
      MCPServer.Register<PatternTools>();
      MCPServer.Register<ManagementTools>();

      var mcpDriver = _configuration[Cx.McpStartupParamProviderKey] ?? "McpPilotNameNotSet";
      using var scope = _scopeFactory.CreateScope();
      var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
      var result = await mediator.Send(new GetAppSessionCommand(mcpDriver), stoppingToken);
      if (result == null) {
        _logger.LogError("Failed to get MCP session for driver {Driver}. MCP Server cannot start without a valid session.", mcpDriver);
        _lifetime.StopApplication();
        return;
      }      
      try {
        await MCPServer.StartAsync(Cx.McpAppName, Cx.AppVersion);
      } finally {
        _lifetime.StopApplication();    // client hung up → host stops → log drains → process exits
      }
    }
  }
}
