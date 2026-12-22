using CustomerSupportPlateform.Domain.Entities;

namespace CustomerSupportPlateform.Tests;

public class OutboxMessageTests
{
    [Fact]
    public void NewMessage_StartsUnprocessedWithZeroAttempts()
    {
        var message = new OutBoxMessage("{}", "SomeEvent");

        Assert.False(message.IsProcessed);
        Assert.Equal(0, message.Attempts);
        Assert.Null(message.DeadLetteredAt);
        Assert.Null(message.NextAttemptAt);
        Assert.True(message.OccurredAt <= DateTime.UtcNow);
    }

    [Fact]
    public void MarkProcessed_ClearsErrorAndSchedulesNothing()
    {
        var message = new OutBoxMessage("{}", "SomeEvent");
        message.MarkAttemptFailed("boom", maxAttempts: 5, backoff: TimeSpan.FromSeconds(30));

        message.MarkProcessed();

        Assert.True(message.IsProcessed);
        Assert.NotNull(message.ProcessedAt);
        Assert.Null(message.LastError);
        Assert.Null(message.NextAttemptAt);
    }

    [Fact]
    public void MarkAttemptFailed_BeforeBudget_SchedulesBackoffAndKeepsMessageAlive()
    {
        var message = new OutBoxMessage("{}", "SomeEvent");

        message.MarkAttemptFailed("transient", maxAttempts: 5, backoff: TimeSpan.FromSeconds(30));

        Assert.Equal(1, message.Attempts);
        Assert.Equal("transient", message.LastError);
        Assert.Null(message.DeadLetteredAt);
        Assert.NotNull(message.NextAttemptAt);
        Assert.True(message.NextAttemptAt > DateTime.UtcNow);
    }

    [Fact]
    public void MarkAttemptFailed_AtBudget_DeadLettersTheMessage()
    {
        var message = new OutBoxMessage("{}", "SomeEvent");

        for (var i = 0; i < 5; i++)
            message.MarkAttemptFailed("poison", maxAttempts: 5, backoff: TimeSpan.FromSeconds(30));

        Assert.Equal(5, message.Attempts);
        Assert.NotNull(message.DeadLetteredAt);
        Assert.Null(message.NextAttemptAt);
    }
}
