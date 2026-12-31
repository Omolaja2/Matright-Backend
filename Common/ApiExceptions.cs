namespace Matright.Api.Common;

public sealed class ApiValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("Validation failed.")
{
    public ApiValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class NotFoundException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);
