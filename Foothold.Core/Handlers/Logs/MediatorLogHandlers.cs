using Foothold.Core.Handlers.Projects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foothold.Core.Handlers.Logs {

  // Not IMcpRequest: a log viewer that logs its own polling never stops.

  /// <summary>A call without its JSON, which is fetched for the selected row only.</summary>
  /// <param name="Provider">The session's app, such as ClaudeDesktop. Empty when the session is unknown.</param>
  /// <param name="ErrorStart">The first 300 characters.</param>
  public record MediatorLogRow(int Id, DateTime CalledAt, string OpName, int DurationMs, bool Success,
    int SessionId, string Provider, string? ErrorStart);

  public record MediatorLogText(string InputJson, string? OutputJson, string? ErrorMsg);

  /// <summary>Newest first, between the two ids, both excluded.</summary>
  /// <param name="HideScans">Leaves out folder scans: every file an agent edits causes one.</param>
  public record GetMediatorLogsQuery(int? AfterId = null, int? BeforeId = null, bool HideScans = false, int MaxResults = 500)
    : IRequest<List<MediatorLogRow>>;

  public record GetMediatorLogTextQuery(int Id) : IRequest<MediatorLogText?>;

  public class GetMediatorLogsQueryHandler(FootholdDb context) : IRequestHandler<GetMediatorLogsQuery, List<MediatorLogRow>> {
    public async Task<List<MediatorLogRow>> Handle(GetMediatorLogsQuery request, CancellationToken cancellationToken) {
      var logs = context.MediatorLogs.AsNoTracking();
      if (request.AfterId is int after) logs = logs.Where(l => l.Id > after);
      if (request.BeforeId is int before) logs = logs.Where(l => l.Id < before);
      if (request.HideScans) logs = logs.Where(l => l.OpName != nameof(ScanProjectFolderCommand));

      var rows =
        from l in logs.OrderByDescending(l => l.Id).Take(request.MaxResults)     // by primary key, so fast at any depth
        join s in context.Sessions on l.SessionId equals s.Id into sessions
        from session in sessions.DefaultIfEmpty()
        orderby l.Id descending
        select new MediatorLogRow(l.Id, l.CalledAt, l.OpName, l.DurationMs, l.Success, l.SessionId,
          session == null ? "" : session.Provider,
          l.ErrorMsg == null ? null : l.ErrorMsg.Substring(0, 300));
      return await rows.ToListAsync(cancellationToken);
    }
  }

  public class GetMediatorLogTextQueryHandler(FootholdDb context) : IRequestHandler<GetMediatorLogTextQuery, MediatorLogText?> {
    public Task<MediatorLogText?> Handle(GetMediatorLogTextQuery request, CancellationToken cancellationToken) =>
      context.MediatorLogs.AsNoTracking()
        .Where(l => l.Id == request.Id)
        .Select(l => new MediatorLogText(l.InputJson, l.OutputJson, l.ErrorMsg))
        .FirstOrDefaultAsync(cancellationToken);
  }
}
