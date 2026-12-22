using CustomerSupportPlateform.Domain.Entities;

namespace CustomerSupportPlateform.Tests;

public class SessionTests
{
    [Fact]
    public void CreateNew_GeneratesIdAndKeepsOwnership()
    {
        var session = Session.CreateNew("user-1", "client-1");

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal("user-1", session.UserId);
        Assert.Equal("client-1", session.ClientId);
        Assert.Equal(0, session.MessageCount);
    }

    [Fact]
    public void SetTitleIfEmpty_TruncatesLongQuestions()
    {
        var session = Session.CreateNew();
        var longQuestion = new string('a', 200);

        session.SetTitleIfEmpty(longQuestion);

        Assert.Equal(120, session.Title!.Length);
    }

    [Fact]
    public void RegisterMessage_IncrementsCounter()
    {
        var session = Session.CreateNew();

        session.RegisterMessage();
        session.RegisterMessage();

        Assert.Equal(2, session.MessageCount);
    }
}
