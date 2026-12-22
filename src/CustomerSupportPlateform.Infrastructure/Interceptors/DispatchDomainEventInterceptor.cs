using CustomerSupportPlateform.Domain.DDD;
using CustomerSupportPlateform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json;

namespace CustomerSupportPlateform.Infrastructure.Interceptors;

/// <summary>
/// Writes every raised domain event to the outbox in the same SaveChanges as the business
/// change, so a rollback never loses an event and a commit never publishes one twice.
/// </summary>
public class DispatchDomainEventInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        DispatchDomainEvent(eventData.Context, cancellationToken);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        DispatchDomainEvent(eventData.Context, CancellationToken.None);
        return base.SavingChanges(eventData, result);
    }

    private static void DispatchDomainEvent(DbContext? context, CancellationToken cancellationToken)
    {
        if (context is null)
            return;

        var entities = context
            .ChangeTracker.Entries<IHasDomainEvent>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .ToList();

        var events = entities.SelectMany(e => e.Entity.DomainEvents).ToList();

        entities.ForEach(e => e.Entity.ClearDomainEvents());

        foreach (var raisedEvent in events)
        {
            var outBoxMessage = new OutBoxMessage(
                payload: JsonSerializer.Serialize(raisedEvent, raisedEvent.GetType()),
                eventType: raisedEvent.GetType().AssemblyQualifiedName!);

            context.Set<OutBoxMessage>().Add(outBoxMessage);
        }
    }
}
