using Foothold.Core.Models;
using Foothold.Core.Service;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Changes {

  // None of these are IMcpRequest: the app polls, and MediatorLogs would fill up with it and with whole texts.

  /// <summary>
  /// Cheap enough to ask every few seconds. The count is there because ids alone miss a change that was reviewed in
  /// another window, and one whose transaction finished after a higher id's.
  /// </summary>
  public record GetChangeMarkQuery : IRequest<ChangeMark>;

  /// <summary>Newest first.</summary>
  public record GetUnreviewedChangesQuery(int MaxResults = 200) : IRequest<List<ChangeDto>>;

  public record GetChangeTextQuery(long ChangeId) : IRequest<ChangeTextDto?>;

  /// <summary>Takes the ids the user saw, so a change that arrived meanwhile isn't marked unseen. Returns how many were marked.</summary>
  public record ReviewChangesCommand(IReadOnlyCollection<long> ChangeIds) : IRequest<int>;

  public class GetChangeMarkQueryHandler(FootholdDb context) : IRequestHandler<GetChangeMarkQuery, ChangeMark> {
    public async Task<ChangeMark> Handle(GetChangeMarkQuery request, CancellationToken cancellationToken) {
      var found = await context.ChangeLogs.AsNoTracking()
        .Where(c => c.ReviewedUtc == null)
        .GroupBy(c => 1)
        .Select(g => new { LastId = g.Max(c => c.Id), Count = g.Count() })
        .FirstOrDefaultAsync(cancellationToken);
      return found == null ? new ChangeMark(0, 0) : new ChangeMark(found.LastId, found.Count);
    }
  }

  public class GetUnreviewedChangesQueryHandler(FootholdDb context) : IRequestHandler<GetUnreviewedChangesQuery, List<ChangeDto>> {
    public async Task<List<ChangeDto>> Handle(GetUnreviewedChangesQuery request, CancellationToken cancellationToken) {
      var query =
        from c in context.ChangeLogs.AsNoTracking()
        where c.ReviewedUtc == null
        join i in context.Items on c.ItemId equals i.Id into items
        from item in items.DefaultIfEmpty()
        join s in context.Sessions on c.SessionId equals s.Id into sessions
        from session in sessions.DefaultIfEmpty()
        orderby c.Id descending
        select new ChangeDto {
          Id = c.Id,
          ItemId = c.ItemId,
          ParentId = item == null ? null : item.ParentId,
          ItemName = item == null ? "" : item.Name,
          Field = c.Field,
          CommandId = c.CommandId,
          Provider = session == null ? "" : session.Provider,
          UserName = session == null ? "" : session.UserName,
          CreatedUtc = c.CreatedUtc,
          HasText = c.Before != null || c.After != null
        };
      var changes = await query.Take(request.MaxResults).ToListAsync(cancellationToken);
      foreach (var c in changes) c.CreatedUtc = DateTime.SpecifyKind(c.CreatedUtc, DateTimeKind.Utc);   // SQL drops the kind
      return changes;
    }
  }

  public class GetChangeTextQueryHandler(FootholdDb context) : IRequestHandler<GetChangeTextQuery, ChangeTextDto?> {
    public async Task<ChangeTextDto?> Handle(GetChangeTextQuery request, CancellationToken cancellationToken) {
      var row = await context.ChangeLogs.AsNoTracking()
        .Where(c => c.Id == request.ChangeId)
        .Select(c => new { c.Before, c.After })
        .FirstOrDefaultAsync(cancellationToken);
      return row == null ? null : new ChangeTextDto(ChangeText.Unpack(row.Before), ChangeText.Unpack(row.After));
    }
  }

  public class ReviewChangesCommandHandler(FootholdDb context) : IRequestHandler<ReviewChangesCommand, int> {
    public async Task<int> Handle(ReviewChangesCommand request, CancellationToken cancellationToken) {
      var ids = request.ChangeIds.ToList();
      DateTime? now = DateTime.UtcNow;
      return await context.ChangeLogs
        .Where(c => ids.Contains(c.Id) && c.ReviewedUtc == null)
        .ExecuteUpdateAsync(set => set.SetProperty(c => c.ReviewedUtc, now), cancellationToken);
    }
  }
}
