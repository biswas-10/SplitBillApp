using System.Net;

namespace SplitBillApp.Services;

// LEARN: Centralizing errorCode -> user-friendly message mapping keeps ViewModels clean
// and ensures every server ProblemDetails code produces actionable guidance for the user.
public static class ApiErrorMapper
{
    public static string ToUserMessage(ApiException ex)
    {
        ArgumentNullException.ThrowIfNull(ex);

        return ex.ErrorCode switch
        {
            "ACCOUNT_FROZEN" =>
                "One or more participating member accounts are frozen. Unfreeze the account before posting.",
            "SPLIT_SUM_MISMATCH" =>
                string.IsNullOrWhiteSpace(ex.Detail)
                    ? "Exact split amounts must add up to the total expense amount."
                    : ex.Detail,
            "DUPLICATE_MEMBER_NAME" =>
                string.IsNullOrWhiteSpace(ex.Detail)
                    ? "Member names must be unique within a group (case-insensitive)."
                    : ex.Detail,
            "CONCURRENCY_CONFLICT" =>
                "Someone else updated this group at the same time. Refresh and try again.",
            "ENTRY_ALREADY_REVERSED" =>
                "This journal entry has already been reversed.",
            "CANNOT_REVERSE_REVERSAL_ENTRY" =>
                "A reversal entry cannot itself be reversed.",
            "GROUP_ARCHIVED" =>
                "This group is archived and no longer accepts changes.",
            "SELF_SETTLEMENT_NOT_ALLOWED" =>
                "Payer and payee must be two different group members.",
            "INVALID_PRECISION" =>
                "Amounts can have at most 2 decimal places.",
            "INVALID_AMOUNT" =>
                "Amount must be greater than zero.",
            "MISSING_IDEMPOTENCY_KEY" =>
                "Missing idempotency key. Please retry the operation.",
            "RESOURCE_NOT_FOUND" or "MEMBER_NOT_FOUND" =>
                string.IsNullOrWhiteSpace(ex.Detail)
                    ? "The requested group or member could not be found."
                    : ex.Detail,
            _ when ex.StatusCode == HttpStatusCode.Conflict =>
                string.IsNullOrWhiteSpace(ex.Detail) ? "Operation conflicts with current group state." : ex.Detail,
            _ =>
                string.IsNullOrWhiteSpace(ex.Detail) ? ex.Message : ex.Detail
        };
    }
}
