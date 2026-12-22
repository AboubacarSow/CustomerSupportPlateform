using CustomerSupportPlateform.Application.Interfaces;

namespace CustomerSupportPlateform.Tests;

public class RagSettingsTests
{
    [Fact]
    public void RetrievedChunk_CarriesDistanceForThresholding()
    {
        var chunk = new RetrievedChunk("some text", 0.12);

        Assert.Equal("some text", chunk.Chunk);
        Assert.Equal(0.12, chunk.Distance);
    }
}
