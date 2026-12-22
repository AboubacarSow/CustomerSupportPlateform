namespace CustomerSupportPlateform.Application.Admin.Features.Dtos;

public record AdminDashboardDto(
    int TotalDocuments,
    int IndexedDocuments,
    int PendingDocuments,
    int IndexingDocuments,
    int FailedDocuments,
    int TotalSessions,
    int TotalMessages,
    int TotalUsers,
    int AdminUsers,
    int DeadLetteredMessages,
    int PendingOutboxMessages,
    IReadOnlyList<DocumentSummaryDto> RecentDocuments,
    IReadOnlyList<SessionSummaryDto> RecentSessions,
    IReadOnlyList<DailyActivityDto> Activity);

public record DocumentSummaryDto(Guid Id, string Title, string Language, string Status,
    DateTimeOffset? IndexedAt, string? LastIndexError, int IndexAttempts);

public record SessionSummaryDto(Guid Id, string? Title, string? UserId, string? ClientId,
    int MessageCount, DateTime CreatedAt, DateTime LastUpdatedAt);

public record DailyActivityDto(DateOnly Date, int Sessions, int Messages);

public record AdminUserDto(string Id, string Email, string FirstName, string LastName,
    IReadOnlyList<string> Roles, bool LockedOut, DateTime CreatedAt);

public record AdminSessionDto(Guid Id, string? Title, string? UserId, string? ClientId,
    int MessageCount, DateTime CreatedAt, DateTime LastUpdatedAt);

public record AdminMessageDto(Guid Id, string Role, string Content, DateTime CreatedAt);
