using Foothold.Core.Constants;
using Foothold.Core.Enums;
using Foothold.Core.Extensions;
using Foothold.Core.Entities;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Todos {

  // For the app's Lines tab. Not IMcpRequest, because it polls the first one.

  /// <summary>The gateways of this machine that are on. Each can have a line.</summary>
  public record GetLineGatewaysQuery : IRequest<List<LineGatewayDto>>;

  public record LineGatewayDto(int Id, string Name);

  /// <summary>What an operator would get for a todo now. Null when it isn't on a desk any more.</summary>
  public record PreviewTodoQuery(int TodoId) : IRequest<TodoPreviewDto?>;

  public record TodoPreviewDto(int TodoId, string Name, string Desk, string Operator, string Instructions, string Request, IReadOnlyList<string> Tools);

  public class GetLineGatewaysQueryHandler(FootholdDb context, IAppSessionService session) : IRequestHandler<GetLineGatewaysQuery, List<LineGatewayDto>> {
    public async Task<List<LineGatewayDto>> Handle(GetLineGatewaysQuery request, CancellationToken cancellationToken) {
      var types = GatewayKind.All.Select(k => (int)k.Type).ToList();
      return await context.Items
        .Where(i => types.Contains(i.ItemTypeId) && !i.IsArchived && i.MachineId == session.MachineId
          && i.Parent != null && i.Parent.ItemTypeId == (int)AItemType.GatewaysModel)
        .OrderBy(i => i.ItemTypeId)
        .Select(i => new LineGatewayDto(i.Id, i.Name))
        .ToListAsync(cancellationToken);
    }
  }

  public class PreviewTodoQueryHandler(FootholdDb context, IMediator mediator) : IRequestHandler<PreviewTodoQuery, TodoPreviewDto?> {
    public async Task<TodoPreviewDto?> Handle(PreviewTodoQuery request, CancellationToken cancellationToken) {
      var todo = await context.Items.AsNoTracking().Include(i => i.Properties).Include(i => i.Parent!).ThenInclude(p => p.Properties)
        .FirstOrDefaultAsync(i => i.Id == request.TodoId && !i.IsArchived, cancellationToken);
      if (todo?.Parent is not { } desk) return null;
      var (instructions, prompt) = await context.BuildPrompts(mediator, todo, cancellationToken);
      var tools = await ToolGuard.ToolsOf(context, desk, cancellationToken);
      var operatorId = desk.PropInt(Cx.ItOperator);
      var name = await context.Items.Where(i => i.Id == operatorId).Select(i => i.Name).FirstOrDefaultAsync(cancellationToken);
      return new TodoPreviewDto(todo.Id, todo.Name, desk.Name, name ?? "", instructions, prompt, tools.Select(t => t.McpCode()).ToList());
    }
  }
}
