using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Commands.DeleteDocument;

public record DeleteDocumentCommand(Guid Id) : IRequest<Unit>;

public class DeleteDocumentHandler(IApplicationDbContext dbContext, ILocalStorage localStorage)
    : IRequestHandler<DeleteDocumentCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await dbContext.KnowledgeDocuments
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new KnowledgeDocumentNotFoundException($"KnowledgeDocument with Id:{request.Id} not found");

        dbContext.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        try { localStorage.ClearDocumentFromTemp(document.StoragePath); }
        catch { /* best effort: the record is already gone */ }

        return Unit.Value;
    }
}

public class DeleteDocumentEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/knowledges/{id:Guid}", async (IMediator sender, Guid id, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteDocumentCommand(id), cancellationToken);
            return Results.NoContent();
        })
        .WithDescription("Deletes a knowledge document and its chunks")
        .WithTags("Knowledges")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
