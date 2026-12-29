using Foothold.Core.Constants;
using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Service;
using Foothold.Core.Tools;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;

namespace Foothold.Core {
  public static class DependencyInjection {
    public static IServiceCollection AddFootholdCore<TContext>(this IServiceCollection services, IConfiguration configuration) where TContext : DbContext {

      services.AddDbContextFactory<FootholdDb>(options => 
        options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
        o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

      services.AddSingleton<MediatorLogWriter>();
      services.AddSingleton<IMediatorLogQueue>(sp => sp.GetRequiredService<MediatorLogWriter>());

      services.AddMediatR(cfg => {
        cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(McpLoggingBehavior<,>));
      });

      services.AddDataProtection()
        .SetApplicationName(Cx.AppName)
        .PersistKeysToFileSystem(new DirectoryInfo(AppPathExt.KeysAppPath)) // or config-driven path
        .SetDefaultKeyLifetime(TimeSpan.FromDays(Cx.KeyLifetimeDays));

      services.AddScoped<ICryptoService, CryptoService>();
      services.AddScoped<IGatewayService, LmStudioGateway>();
      services.AddScoped<IGatewayService, ClaudeGateway>();
      services.AddScoped<IGatewayService, GrokGateway>();
      services.AddSingleton<IItemCacheService, ItemCacheService>();
      services.AddSingleton<IItemTypeLookupComboProvider, ItemTypeLookupComboProvider>();
      services.AddSingleton<IAppSessionService, AppSessionService>();
      services.AddSingleton<ToolGuard>();

      services.AddHostedService<MediatorLogHostedService>();
      return services;
    }

    public static IServiceCollection AddFootholdMCPCore(this IServiceCollection services, IConfiguration configuration) {
      AddFootholdCore<FootholdDb>(services, configuration);
      services.AddSingleton<ISummaryToolsHandler, SummaryToolsHandler>();
      services.AddHostedService<FootholdMcpHostedService>();
      return services;
    }



  }

}
