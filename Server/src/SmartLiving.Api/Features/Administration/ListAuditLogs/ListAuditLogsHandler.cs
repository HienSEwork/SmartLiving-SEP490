using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-96 View Audit Logs: newest first, filtered and paged. Read-only; nothing in the application edits or deletes logs.</summary>
public sealed class ListAuditLogsHandler(SmartLivingDbContext context)
{
    public const int MaxPageSize = 100;

    /// <summary>The code Auth writes when a session is renewed (AuthAuditService.TokenRefresh).</summary>
    private const string SessionRefreshAction = "TOKEN_REFRESH";

    public async Task<AuditLogPage> HandleAsync(ListAuditLogsQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Số trang phải từ 1 trở lên.", "page");
        }
        if (query.PageSize is < 1 or > MaxPageSize)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"Số dòng mỗi trang phải từ 1 đến {MaxPageSize}.", "pageSize");
        }
        if (query.From is { } from && query.To is { } to && from > to)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Ngày bắt đầu không được sau ngày kết thúc.", "from");
        }

        var logs = context.Set<AuditLog>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            // Features spell their codes differently (USER_LOCKED, ConfirmPayment), so the exact code matches in any case:
            // LIKE without wildcards is case-insensitive on SQL Server and SQLite; '_' and '%' are escaped.
            var action = query.Action.Trim().Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
            logs = logs.Where(l => EF.Functions.Like(l.Action, action, "\\"));
        }
        else if (query.HideSessionRefresh)
        {
            // A silent session renewal is logged every few minutes per signed-in user and buries the real actions.
            logs = logs.Where(l => l.Action != SessionRefreshAction);
        }
        if (!string.IsNullOrWhiteSpace(query.EntityName))
        {
            var entity = query.EntityName.Trim();
            logs = logs.Where(l => l.EntityName == entity);
        }
        if (query.ActorId is { } actorId)
        {
            logs = logs.Where(l => l.ActorUserId == actorId);
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            logs = logs.Where(l => EF.Functions.Like(l.EntityId, pattern) || (l.Detail != null && EF.Functions.Like(l.Detail, pattern)));
        }
        if (query.From is { } start)
        {
            var since = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            logs = logs.Where(l => l.CreatedAt >= since);
        }
        if (query.To is { } end)
        {
            var before = end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            logs = logs.Where(l => l.CreatedAt < before);
        }

        var total = await logs.CountAsync(cancellationToken);
        var rows = await (
                from log in logs
                join user in context.Set<User>().AsNoTracking() on log.ActorUserId equals user.Id into actors
                from actor in actors.DefaultIfEmpty()
                orderby log.CreatedAt descending, log.Id
                select new AuditLogResponse(log.Id, log.ActorUserId, actor != null ? actor.Email : null,
                    actor != null ? actor.DisplayName : null, log.Action, log.EntityName, log.EntityId, log.Detail,
                    log.IpAddress, log.CreatedAt))
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new AuditLogPage(rows, query.Page, query.PageSize, total);
    }
}
