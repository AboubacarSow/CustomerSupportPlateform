using CustomerSupportPlateform.Application.Admin.Features.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.Admin.Features.Queries.GetDashboard;

public record GetDashboardQuery : IRequest<AdminDashboardDto>;

public class GetDashboardHandler(IApplicationDbContext dbContext, IUserAuthService users)
    : IRequestHandler<GetDashboardQuery, AdminDashboardDto>
{
    private const int RecentCount = 5;

    public async ValueTask<AdminDashboardDto> Handle(GetDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var documents = dbContext.KnowledgeDocuments;
        var sessions = dbContext.Sessions;
        var messages = dbContext.ConversationMessages;
        var outbox = dbContext.OutBoxMessages;

        var totalDocuments = await documents.CountAsync(cancellationToken);
        var indexed = await documents.CountAsync(d => d.Status == IndexStatus.Indexed, cancellationToken);
        var pending = await documents.CountAsync(d => d.Status == IndexStatus.Pending, cancellationToken);
        var indexing = await documents.CountAsync(d => d.Status == IndexStatus.Indexing, cancellationToken);
        var failed = await documents.CountAsync(d => d.Status == IndexStatus.Failed, cancellationToken);

        var totalSessions = await sessions.CountAsync(cancellationToken);
        var totalMessages = await messages.CountAsync(cancellationToken);

        var allUsers = await users.ListUsersAsync(cancellationToken);
        var adminUsers = allUsers.Count(u => u.Roles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase));

        var deadLettered = await outbox.CountAsync(o => o.DeadLetteredAt != null, cancellationToken);
        var pendingOutbox = await outbox.CountAsync(o => !o.IsProcessed && o.DeadLetteredAt == null,
            cancellationToken);

        var recentDocuments = await documents
            .OrderByDescending(d => d.CreatedAt)
            .Take(RecentCount)
            .Select(d => new DocumentSummaryDto(d.Id, d.Title, d.Language.ToString(), d.Status.ToString(),
                d.IndexedAt, d.LastIndexError, d.IndexAttempts))
            .ToListAsync(cancellationToken);

        var recentSessions = await sessions
            .OrderByDescending(s => s.LastUpdatedAt)
            .Take(RecentCount)
            .Select(s => new SessionSummaryDto(s.Id, s.Title, s.UserId, s.ClientId, s.MessageCount,
                s.CreatedAt, s.LastUpdatedAt))
            .ToListAsync(cancellationToken);

        // Sessions opened and messages exchanged over the last 7 days, grouped by UTC day.
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var sessionsPerDay = await sessions
            .Where(s => s.CreatedAt >= since)
            .GroupBy(s => s.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var messagesPerDay = await messages
            .Where(m => m.CreatedAt >= since)
            .GroupBy(m => m.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var activity = Enumerable.Range(0, 7)
            .Select(i => since.AddDays(i))
            .Select(day => new DailyActivityDto(
                DateOnly.FromDateTime(day),
                sessionsPerDay.FirstOrDefault(x => x.Date == day)?.Count ?? 0,
                messagesPerDay.FirstOrDefault(x => x.Date == day)?.Count ?? 0))
            .ToList();

        return new AdminDashboardDto(
            totalDocuments, indexed, pending, indexing, failed,
            totalSessions, totalMessages, allUsers.Count, adminUsers,
            deadLettered, pendingOutbox,
            recentDocuments, recentSessions, activity);
    }
}

public class GetDashboardEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/dashboard", async (IMediator sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetDashboardQuery(), cancellationToken);
            return Results.Ok(result);
        })
        .WithDescription("Aggregated counters and recent activity for the admin panel")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
