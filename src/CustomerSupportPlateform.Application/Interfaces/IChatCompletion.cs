namespace CustomerSupportPlateform.Application.Interfaces;

public interface IChatCompletion
{
    ModelsEnvironment Environment { get; }

    Task<string> RequestAsync(Guid sessionId, List<string> context, string question,
        CancellationToken cancellationToken = default);
}
