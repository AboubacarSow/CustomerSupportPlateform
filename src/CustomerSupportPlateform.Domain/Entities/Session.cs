namespace CustomerSupportPlateform.Domain.Entities;

public class Session : BaseEntity
{
    /// <summary>Authenticated owner of the conversation. Null for anonymous widget sessions.</summary>
    public string? UserId { get; private set; }

    /// <summary>Opaque id of the client installation that opened the session (widget or mobile app).</summary>
    public string? ClientId { get; private set; }

    public string? Title { get; private set; }

    public int MessageCount { get; private set; }

    public void SetLastUpdatedAt()
    {
        LastUpdatedAt = DateTime.UtcNow;
    }

    public void RegisterMessage()
    {
        MessageCount++;
        LastUpdatedAt = DateTime.UtcNow;
    }

    public void SetTitleIfEmpty(string title)
    {
        if (string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(title))
        {
            Title = title.Length > 120 ? title[..120] : title;
        }
    }

    private Session()
    {
        Id = Guid.NewGuid();
    }

    private Session(string? userId, string? clientId)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        ClientId = clientId;
    }

    public static Session CreateNew() => new();

    public static Session CreateNew(string? userId, string? clientId) => new(userId, clientId);

    public static Session CreateNew(Guid id, string? userId, string? clientId) => new(userId, clientId)
    {
        Id = id
    };
}
