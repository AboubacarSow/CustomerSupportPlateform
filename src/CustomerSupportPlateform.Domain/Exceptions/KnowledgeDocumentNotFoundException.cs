namespace CustomerSupportPlateform.Domain.Exceptions;

public class KnowledgeDocumentNotFoundException(string message) : NotFoundException(message)
{
}

public class FileUploadedExtensionException(string extensions) :
    Exception($"Uploaded File extension must be in :{extensions}")
{
}

public class EmbeddingGenerationException(string message, Exception? inner = null)
    : Exception(message, inner)
{
}

public class ChatCompletionException(string message, Exception? inner = null)
    : Exception(message, inner)
{
}

public class InvalidCredentialsException(string message) : Exception(message)
{
}
