using CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Commands.UploadDocument;


public record UploadDocumentResponse(Guid Id, string Title, string? Description, IndexStatus IndexStatus);

public class UploadDocumentEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/knowledges", Handle)
            .Produces<UploadDocumentResponse>((int)HttpStatusCode.OK)
            .WithDescription("Uploads Knowledge Document")
            .WithTags("Knowledges")
            .DisableAntiforgery()
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }

    private async Task<IResult> Handle([FromServices] IMediator sender,
        [FromForm] string title,
        [FromForm] string description,
        [FromForm] Language language,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var (documentId, documentTitle, documentDescription, documentStatus) =
            await sender.Send(new UploadDocumentCommand(title, description, language, file), cancellationToken);

        return Results.Ok(new UploadDocumentResponse(documentId, documentTitle, documentDescription, documentStatus));
    }
}
