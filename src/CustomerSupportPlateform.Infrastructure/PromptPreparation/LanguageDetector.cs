using System.Text.RegularExpressions;

namespace CustomerSupportPlateform.Infrastructure.PromptPreparation;

/// <summary>
/// Lightweight language detector for the two supported languages (English, Turkish).
/// Combines Turkish-specific characters with a small Turkish/English stopword list so that
/// short questions written without diacritics ("fiyat nedir") are still classified correctly.
/// </summary>
public static class LanguageDetector
{
    private static readonly char[] TurkishSpecificChars =
        ['ç', 'ğ', 'ı', 'ö', 'ş', 'ü', 'Ç', 'Ğ', 'İ', 'Ö', 'Ş', 'Ü'];

    private static readonly HashSet<string> TurkishStopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ve", "veya", "ile", "için", "nedir", "nasıl", "nerede", "hangi", "kaç", "mı", "mi", "mu", "mü",
        "ne", "neler", "bir", "bu", "şu", "da", "de", "dan", "den", "olan", "olarak", "gibi", "kadar",
        "sonra", "önce", "çok", "daha", "en", "ama", "ancak", "fakat", "ya", "yani", "değil", "var", "yok",
        "istiyorum", "lazım", "gerek", "yardım", "destek", "fiyat", "ücret", "süre", "hakkında", "bilgi",
        "alabilir", "miyim", "mıyım", "yapabilir", "yapılır", "kullanılır", "sağlar", "sağlıyor", "verir",
        "hizmet", "hizmetler", "ürün", "ürünler", "şirket", "şirketiniz", "siz", "sizin", "biz", "bize",
        "ben", "beni", "bana", "onu", "onun", "kendi", "tüm", "her", "bazı", "diğer", "aynı", "farklı",
        "nelerdir", "nedir", "nasıldır", "nerededir", "hangileri", "hangisi", "kaçtır", "mıdır", "midir",
        "mudur", "müdür", "misiniz", "mısınız", "musunuz", "müsünüz", "isterim", "isteriz", "olur",
        "olurmu", "eder", "yapar", "verir", "sağlar", "kullanır", "neler", "kimdir", "kimler"
    };

    private static readonly HashSet<string> EnglishStopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "or", "for", "with", "what", "how", "where", "which", "who", "why", "when",
        "is", "are", "was", "were", "be", "been", "being", "am", "do", "does", "did", "can", "could",
        "will", "would", "should", "shall", "may", "might", "must", "have", "has", "had", "this",
        "that", "these", "those", "there", "here", "of", "to", "in", "on", "at", "by", "from", "as",
        "about", "into", "over", "after", "before", "not", "no", "yes", "you", "your", "yours", "we",
        "our", "us", "they", "them", "their", "it", "its", "i", "me", "my", "need", "want", "help",
        "support", "price", "cost", "time", "service", "services", "product", "products", "company",
        "please", "tell", "know", "give", "get", "does", "explain"
    };

    private static readonly Regex WordRegex = new(@"[\p{L}']+", RegexOptions.Compiled);

    public static Language Detect(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Language.English;

        if (text.Any(c => TurkishSpecificChars.Contains(c)))
            return Language.Turkish;

        var words = WordRegex.Matches(text.ToLowerInvariant())
            .Select(m => m.Value)
            .ToList();

        var turkishHits = words.Count(w => TurkishStopwords.Contains(w));
        var englishHits = words.Count(w => EnglishStopwords.Contains(w));

        if (turkishHits > englishHits) return Language.Turkish;
        if (englishHits > turkishHits) return Language.English;

        // Tie: fall back to English, the default for short ambiguous input.
        return Language.English;
    }
}
