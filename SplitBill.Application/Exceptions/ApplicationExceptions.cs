namespace SplitBill.Application.Exceptions;

public sealed class NotFoundException(string resourceName, object key, string errorCode = "RESOURCE_NOT_FOUND")
    : Exception($"{resourceName} '{key}' was not found.")
{
    public string ResourceName { get; } = resourceName;
    public object Key { get; } = key;
    public string ErrorCode { get; } = errorCode;
}

public sealed class ForbiddenAccessException(string message = "You do not have permission to access or modify this group.")
    : Exception(message);

public sealed class InvalidCredentialsException(string message = "Invalid username or password.")
    : Exception(message);

public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class DuplicateIdempotencyKeyException(Guid groupId, string idempotencyKey, Exception? innerException = null)
    : Exception($"Idempotency key '{idempotencyKey}' already exists for group '{groupId}'.", innerException)
{
    public Guid GroupId { get; } = groupId;
    public string IdempotencyKey { get; } = idempotencyKey;
}

public sealed class DuplicateUsernameException(string username, Exception? innerException = null)
    : Exception($"Username '@{username}' is already taken.", innerException)
{
    public string Username { get; } = username;
}

public sealed class DuplicatePhoneNumberException(string fullPhone, Exception? innerException = null)
    : Exception($"Phone number '{fullPhone}' is already registered.", innerException)
{
    public string FullPhone { get; } = fullPhone;
}

public sealed class RequestValidationException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}
