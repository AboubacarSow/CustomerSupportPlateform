namespace CustomerSupportPlateform.Domain.Entities;

public class OutBoxMessage
{
    public Guid Id { get; set; }
    public string Payload { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public bool IsProcessed { get; set; }

    /// <summary>Number of failed delivery attempts. Reset to 0 on success.</summary>
    public int Attempts { get; set; }

    /// <summary>Last error observed while delivering this message, if any.</summary>
    public string? LastError { get; set; }

    /// <summary>Set when the message exhausted its retry budget and was moved to the dead-letter state.</summary>
    public DateTime? DeadLetteredAt { get; set; }

    /// <summary>Earliest moment the message may be retried (used for exponential backoff).</summary>
    public DateTime? NextAttemptAt { get; set; }

    public OutBoxMessage() { }

    public OutBoxMessage(string payload, string eventType)
    {
        Id = Guid.NewGuid();
        Payload = payload;
        EventType = eventType;
        OccurredAt = DateTime.UtcNow;
        IsProcessed = false;
        Attempts = 0;
    }

    public void MarkProcessed()
    {
        IsProcessed = true;
        ProcessedAt = DateTime.UtcNow;
        LastError = null;
        NextAttemptAt = null;
    }

    /// <summary>Records a failed attempt and schedules the next retry, or dead-letters the message.</summary>
    public void MarkAttemptFailed(string error, int maxAttempts, TimeSpan backoff)
    {
        Attempts++;
        LastError = error;

        if (Attempts >= maxAttempts)
        {
            DeadLetteredAt = DateTime.UtcNow;
            NextAttemptAt = null;
            return;
        }

        NextAttemptAt = DateTime.UtcNow.Add(backoff);
    }
}
