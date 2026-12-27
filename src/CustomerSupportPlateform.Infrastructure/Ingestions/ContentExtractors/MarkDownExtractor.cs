using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Text;

namespace CustomerSupportPlateform.Infrastructure.Ingestions.ContentExtractors;

internal class MarkDownExtractor : IContentExtractor
{
   public string Format => TextContentTypes.MD;

    public string ExtractContent(Stream contentStream)
    {
         ArgumentNullException.ThrowIfNull(contentStream);
         using var reader = new StreamReader(contentStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
         var markdown = reader.ReadToEnd();

        return Normalize(markdown);
    }

    private static string Normalize(string markdown)
    {
        return markdown
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\t", "    ")
            .Replace("\u00A0", " ")
            .Trim();
    }
}