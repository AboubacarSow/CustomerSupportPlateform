using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Commands.UploadDocument;

public record UploadDocumentCommand(string Title, string Description, Language Language, IFormFile File) :
    IRequest<(Guid, string, string, IndexStatus)>;

public class UploadDocumentValidator : AbstractValidator<UploadDocumentCommand>
{
    private static readonly long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    public UploadDocumentValidator()
    {
        RuleFor(d => d.Title).NotEmpty()
            .WithMessage("Title Field cannot be Empty")
            .MaximumLength(300)
            .WithMessage("Title must not exceed 300 characters");

        RuleFor(d => d.Description)
            .MaximumLength(2000)
            .WithMessage("Description must not exceed 2000 characters");

        RuleFor(d => d.File).NotNull()
            .WithMessage("File is required");

        RuleFor(d => d.File!.Length)
            .GreaterThan(0).WithMessage("File cannot be empty")
            .LessThanOrEqualTo(MaxFileSizeBytes).WithMessage("File must not exceed 10 MB");

        RuleFor(d => d.Language).NotEmpty()
            .IsInEnum()
            .WithMessage("Language is required");
    }
}

public class UploadDocumentHandler(IBlobStorage blobStorage,
    IApplicationDbContext dbContext) : IRequestHandler<UploadDocumentCommand, (Guid, string, string, IndexStatus)>
{
    private static readonly HashSet<string> _extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".pdf", ".docx"
    };

    public async ValueTask<(Guid, string, string, IndexStatus)> Handle(UploadDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var fileExtension = Path.GetExtension(request.File.FileName);
        if (!_extensions.Contains(fileExtension))
        {
            throw new FileUploadedExtensionException(string.Join(" ,", _extensions));
        }

        await using var fileStream = request.File.OpenReadStream();
        var storageId = await blobStorage.UploadAsync(
            fileStream,
            string.IsNullOrWhiteSpace(request.File.ContentType) ? "application/octet-stream" : request.File.ContentType,
            cancellationToken);
        var storageKey = storageId.ToString("N");

        var document = await dbContext.KnowledgeDocuments
            .FirstOrDefaultAsync(x => x.OriginalFileName == request.File.FileName
                                      && x.Language == request.Language, cancellationToken);

        if (document is not null)
        {
            document.UpgradeDocumentContent(request.Title, request.Description, request.File.Length, storageKey);
            document.RaiseDomainEvent(new KnowledgeDocumentContentUpgradedEvent(document.Id,
                document.ContentType, storageKey));

            await dbContext.SaveChangesAsync(cancellationToken);

            return (document.Id, document.Title, document.Description ?? string.Empty, document.Status);
        }

        var knowledgeDocument = KnowledgeDocument.Create(request.Title, request.Description,
            request.File.FileName,
            request.File.ContentType,
            storageKey, request.File.Length,
            request.Language);

        dbContext.Add(knowledgeDocument);

        await dbContext.SaveChangesAsync(cancellationToken);

        return (knowledgeDocument.Id,
            knowledgeDocument.Title,
            knowledgeDocument.Description ?? string.Empty,
            knowledgeDocument.Status);
    }
}
