namespace SplitBill.Domain.Exceptions;

// LEARN: Never throw HTTP status codes (400, 409, 422) from Domain.
// Instead, expose stable machine-readable DomainErrorCode values.
// In Phase 2, your ASP.NET Core global exception handler maps each DomainErrorCode to RFC 7807 ProblemDetails.
public enum DomainErrorCode
{
    InvalidGroupName,
    InvalidMemberName,
    DuplicateMemberName,
    GroupArchived,
    MemberNotFound,
    AccountFrozen,
    CurrencyMismatch,
    InvalidAmount,
    InvalidPrecision,
    InvalidTitle,
    InvalidIdempotencyKey,
    EmptyParticipants,
    DuplicateParticipant,
    SplitSumMismatch,
    SelfSettlementNotAllowed,
    EntryGroupMismatch,
    EntryAlreadyReversed,
    CannotReverseReversalEntry,
    UnbalancedJournalEntry,
    GroupBalanceInvariantViolated
}

public sealed class DomainException : Exception
{
    public DomainErrorCode ErrorCode { get; }

    // LEARN: Carrying optional structured metadata (e.g., offending AccountId or Expected vs Actual sum)
    // lets Phase 2 ProblemDetails extensions give the MAUI client exact context without parsing error strings.
    public IReadOnlyDictionary<string, object?> Metadata { get; }

    public DomainException(
        DomainErrorCode errorCode,
        string message,
        IReadOnlyDictionary<string, object?>? metadata = null)
        : base(message)
    {
        ErrorCode = errorCode;
        Metadata = metadata ?? new Dictionary<string, object?>();
    }
}