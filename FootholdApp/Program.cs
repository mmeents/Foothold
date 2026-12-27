using FootholdApp.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FootholdApp {
  internal static class Program {
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main() {
      // To customize application configuration such as set high DPI settings or default font,
      // see https://aka.ms/applicationconfiguration.
      ApplicationConfiguration.Initialize();
      using var host = AppServiceExts.BuildHost();
      host.Start();
      try {
        var form1 = host.Services.GetRequiredService<Form1>();
        Application.Run(form1);
      } finally {
        Task.Run(() => host.StopAsync(TimeSpan.FromSeconds(2))).GetAwaiter().GetResult();
      }      
    }
  }
}