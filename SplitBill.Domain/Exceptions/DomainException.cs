namespace SplitBill.Domain.Exceptions;

public enum DomainErrorCode
{
    InvalidUsername,
    InvalidDisplayName,
    InvalidPasswordHash,
    InvalidPhoneNumber,
    InvalidGroupName,
    InvalidMemberName,
    DuplicateMemberName,
    DuplicateGroupMember,
    InvitationNotAccepted,
    InvitationAlreadyResponded,
    CreatorCannotDecline,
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
