
using MediatR;


namespace Foothold.Api.Extensions {


  public static class ItemSummaryEndpoint {

    public static WebApplication MapSummaryEndpoints(this WebApplication app) {
      
      var group = app.MapGroup("/api/summaries").WithTags("Item Summaries");

      group.MapGet("/projects", async () => {
        try {          
          return Results.Ok(true);
        } catch (Exception ex) {
          Console.WriteLine($"Error mapping summary endpoints: {ex.Message}");
          return Results.BadRequest("yea, no. excepted, check logs...");
        }
      }).WithName("ListProjects").WithDescription("List all projects with summaries.");


      return app;
    }
  }
}
