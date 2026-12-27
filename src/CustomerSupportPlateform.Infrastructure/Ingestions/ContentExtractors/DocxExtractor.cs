using DocumentFormat.OpenXml.Packaging;
using System.Text;

namespace CustomerSupportPlateform.Infrastructure.Ingestions.ContentExtractors;

internal class DocxExtractor : IContentExtractor
{
    public string Format => TextContentTypes.DOCX;
    public string ExtractContent(Stream contentStream)
    {
        ArgumentNullException.ThrowIfNull(contentStream);
        using var wordProcessingDoc = WordprocessingDocument.Open(contentStream, false);
       
        var body = wordProcessingDoc.MainDocumentPart?.Document!.Body;

        return body?.InnerText
            ?? throw new InvalidDataException("The DOCX document does not contain a document body.");
    }
}
