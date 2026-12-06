namespace SplitBill.Application.Exceptions;

// LEARN: Infrastructure catches database-specific exceptions (like Npgsql PostgresException 23505
// or EF DbUpdateConcurrencyException) and translates them into these technology-agnostic
// Application exceptions so Application never depends on EF Core or Npgsql.

public sealed class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} '{key}' was not found.")
{
    public string ResourceName { get; } = resourceName;
    public object Key { get; } = key;
}

public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class DuplicateIdempotencyKeyException(Guid groupId, string idempotencyKey, Exception? innerException = null)
    : Exception($"Idempotency key '{idempotencyKey}' already exists for group '{groupId}'.", innerException)
{
    public Guid GroupId { get; } = groupId;
    public string IdempotencyKey { get; } = idempotencyKey;
}

public sealed class RequestValidationException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}