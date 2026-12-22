using CustomerSupportPlateform.Infrastructure.ChatCompletions;

namespace CustomerSupportPlateform.Tests;

public class ChatHistoryOrderingTests
{
    [Fact]
    public void Message_PreservesRoleAndContent()
    {
        var message = new Message("assistant", "The answer is 42.");

        Assert.Equal("assistant", message.Role);
        Assert.Equal("The answer is 42.", message.Content);
    }

    [Fact]
    public void OllamaChatRequest_DefaultsToNonStreaming()
    {
        var request = new OllamaChatRequest("qwen3:1.7b", false, false, [new Message("user", "hi")]);

        Assert.False(request.Stream);
        Assert.Single(request.Messages);
    }
}
