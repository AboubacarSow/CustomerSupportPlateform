using CustomerSupportPlateform.Infrastructure.Ingestions;

namespace CustomerSupportPlateform.Tests;

public class ContentCleanerTests
{
    [Fact]
    public void Clean_PreservesTurkishCharacters()
    {
        var cleaner = new ContentCleaner();

        var result = cleaner.Clean("Çalışanlarımız için güvenlik politikası: ğüşıöç");

        Assert.Contains("Çalışanlarımız", result);
        Assert.Contains("güvenlik", result);
        Assert.Contains("politikası", result);
        Assert.Contains("ğüşıöç", result);
    }

    [Fact]
    public void Clean_StripsControlCharactersAndUrls()
    {
        var cleaner = new ContentCleaner();

        var result = cleaner.Clean("Hello\u0007 world visit https://example.com/page now");

        Assert.DoesNotContain("example.com", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\u0007", result, StringComparison.Ordinal);
        Assert.Contains("Hello", result);
        Assert.Contains("world", result);
    }

    [Fact]
    public void Clean_CollapsesRepeatedWhitespaceAndBlankLines()
    {
        var cleaner = new ContentCleaner();

        var result = cleaner.Clean("a    b\n\n\n\n\nc");

        Assert.Equal("a b\n\nc", result);
    }

    [Fact]
    public void Clean_EmptyInput_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, new ContentCleaner().Clean("   "));
    }
}
