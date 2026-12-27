using Foothold.Core.Extensions;
using Foothold.Core.Handlers.Pipeline;
using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;

namespace Foothold.Core.Handlers.Items {

  /// <summary>Reads any item, a page at a time. Null when there is no such item or it is archived.</summary>
  /// <param name="StartLine">First content line. Above 1 returns lines only.</param>
  /// <param name="StartNode">First child node. Above 1 returns nodes only.</param>
  /// <param name="Property">Read this property's value as the content, for values too long for the property list.</param>
  public record GetItemQuery(
    int ItemId,
    int StartLine = 1,
    int StartNode = 1,
    string? Property = null
  ) : IMcpRequest, IRequest<ItemPageDto?>;

  public class GetItemQueryHandler(FootholdDb context, IAppSessionService session)
    : IRequestHandler<GetItemQuery, ItemPageDto?> {

    public async Task<ItemPageDto?> Handle(GetItemQuery request, CancellationToken cancellationToken) =>
      await context.GetItemPage(request.ItemId, session.MachineId,
        request.StartLine, request.StartNode, request.Property, cancellationToken);
  }
}
