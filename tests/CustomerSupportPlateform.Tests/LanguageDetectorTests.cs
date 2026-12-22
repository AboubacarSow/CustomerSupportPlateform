using CustomerSupportPlateform.Domain.Constants;
using CustomerSupportPlateform.Infrastructure.PromptPreparation;

namespace CustomerSupportPlateform.Tests;

public class LanguageDetectorTests
{
    [Theory]
    [InlineData("What services do you offer?", Language.English)]
    [InlineData("How can I contact support?", Language.English)]
    [InlineData("Hizmetleriniz nelerdir?", Language.Turkish)]
    [InlineData("Fiyat nedir", Language.Turkish)]
    [InlineData("Ürün hakkında bilgi alabilir miyim", Language.Turkish)]
    [InlineData("Merhaba, yardım istiyorum", Language.Turkish)]
    public void Detect_ReturnsExpectedLanguage(string text, Language expected)
    {
        Assert.Equal(expected, LanguageDetector.Detect(text));
    }

    [Fact]
    public void Detect_ShortQuestionWithoutDiacritics_IsStillTurkish()
    {
        // "fiyat nedir" has no Turkish-specific characters, so the stopword list must decide.
        Assert.Equal(Language.Turkish, LanguageDetector.Detect("fiyat nedir"));
    }

    [Fact]
    public void Detect_EmptyText_DefaultsToEnglish()
    {
        Assert.Equal(Language.English, LanguageDetector.Detect("   "));
    }
}
