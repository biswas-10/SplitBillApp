using SplitBillApp.Models;

namespace SplitBillApp.Services;

public sealed class InMemoryMockSplitLedgerService : ISplitLedgerApiService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<Guid, GroupStore> _groups = [];
    private readonly HashSet<Guid> _processedIdempotencyKeys = [];

    private sealed class GroupStore
    {
        public Guid GroupId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Currency { get; init; } = "NPR";
        public DateTimeOffset CreatedAtUtc { get; init; }
        public Guid CurrentUserAccountId { get; init; }
        public List<MemberRecord> Members { get; init; } = [];
        public List<JournalEntryDto> Entries { get; init; } = [];
    }

    private sealed class MemberRecord
    {
        public Guid AccountId { get; init; }
        public string DisplayName { get; init; } = string.Empty;
        public AccountStatus Status { get; set; }
        public bool IsCurrentUser { get; init; }
    }

    public InMemoryMockSplitLedgerService()
    {
        SeedRealisticData();
    }

    private void SeedRealisticData()
    {
        // Group 1: Pokhara Lakeside Trip (NPR, 4 members, 1 frozen account, uneven splits, reversal demo)
        var pokharaId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var aaravId = Guid.Parse("a1111111-1111-1111-1111-111111111111");
        var sitaId = Guid.Parse("b2222222-2222-2222-2222-222222222222");
        var rohanId = Guid.Parse("c3333333-3333-3333-3333-333333333333");
        var mayaId = Guid.Parse("d4444444-4444-4444-4444-444444444444");

        var paraglidingEntryId = Guid.Parse("e1000000-0000-0000-0000-000000000001");
        var dinnerEntryId = Guid.Parse("e2000000-0000-0000-0000-000000000002");
        var taxiReversedId = Guid.Parse("e3000000-0000-0000-0000-000000000003");
        var taxiReversalId = Guid.Parse("e4000000-0000-0000-0000-000000000004");
        var settlementId = Guid.Parse("e5000000-0000-0000-0000-000000000005");

        var pokhara = new GroupStore
        {
            GroupId = pokharaId,
            Name = "Pokhara Lakeside Trip",
            Currency = "NPR",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-5),
            CurrentUserAccountId = aaravId,
            Members =
            [
                new MemberRecord { AccountId = aaravId, DisplayName = "You (Aarav)", Status = AccountStatus.Active, IsCurrentUser = true },
                new MemberRecord { AccountId = sitaId, DisplayName = "Sita Gurung", Status = AccountStatus.Active },
                new MemberRecord { AccountId = rohanId, DisplayName = "Rohan Thapa", Status = AccountStatus.Active },
                new MemberRecord { AccountId = mayaId, DisplayName = "Maya Rai", Status = AccountStatus.Frozen }
            ],
            Entries =
            [
                // 1. Paragliding & Boating: 10,000.00 NPR paid by Aarav, split 3 ways (3,333.34 + 3,333.33 + 3,333.33)
                new JournalEntryDto(
                    EntryId: paraglidingEntryId,
                    GroupId: pokharaId,
                    Title: "Sarangkot Paragliding & Fewa Boat",
                    EntryType: EntryType.ExpenseSplit,
                    Status: EntryStatus.Posted,
                    TotalAmount: 10000.00m,
                    Currency: "NPR",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddDays(-3),
                    ReversedEntryId: null,
                    Lines:
                    [
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Credit, 10000.00m),
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Debit, 3333.34m),
                        new(Guid.NewGuid(), sitaId, "Sita Gurung", LedgerDirection.Debit, 3333.33m),
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Debit, 3333.33m)
                    ]),

                // 2. Duplicate Taxi Entry (Reversed)
                new JournalEntryDto(
                    EntryId: taxiReversedId,
                    GroupId: pokharaId,
                    Title: "Airport Taxi (Duplicate Entry)",
                    EntryType: EntryType.ExpenseSplit,
                    Status: EntryStatus.Reversed,
                    TotalAmount: 1200.00m,
                    Currency: "NPR",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddDays(-2).AddHours(-4),
                    ReversedEntryId: null,
                    Lines:
                    [
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Credit, 1200.00m),
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Debit, 600.00m),
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Debit, 600.00m)
                    ]),

                // 3. Reversal Entry offsetting the Duplicate Taxi Entry
                new JournalEntryDto(
                    EntryId: taxiReversalId,
                    GroupId: pokharaId,
                    Title: "REVERSAL: Airport Taxi (Duplicate Entry)",
                    EntryType: EntryType.Reversal,
                    Status: EntryStatus.Posted,
                    TotalAmount: 1200.00m,
                    Currency: "NPR",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddDays(-2).AddHours(-3),
                    ReversedEntryId: taxiReversedId,
                    Lines:
                    [
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Debit, 1200.00m),
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Credit, 600.00m),
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Credit, 600.00m)
                    ]),

                // 4. Lakeside Thakali Dinner (Uneven split involving Maya before her account was frozen)
                new JournalEntryDto(
                    EntryId: dinnerEntryId,
                    GroupId: pokharaId,
                    Title: "Lakeside Thakali Dinner",
                    EntryType: EntryType.ExpenseSplit,
                    Status: EntryStatus.Posted,
                    TotalAmount: 4250.00m,
                    Currency: "NPR",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddDays(-1),
                    ReversedEntryId: null,
                    Lines:
                    [
                        new(Guid.NewGuid(), sitaId, "Sita Gurung", LedgerDirection.Credit, 4250.00m),
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Debit, 1150.00m),
                        new(Guid.NewGuid(), sitaId, "Sita Gurung", LedgerDirection.Debit, 1000.00m),
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Debit, 1050.00m),
                        new(Guid.NewGuid(), mayaId, "Maya Rai", LedgerDirection.Debit, 1050.00m)
                    ]),

                // 5. Partial Settlement from Rohan to Aarav
                new JournalEntryDto(
                    EntryId: settlementId,
                    GroupId: pokharaId,
                    Title: "Settlement: Rohan Thapa → You (Aarav)",
                    EntryType: EntryType.Settlement,
                    Status: EntryStatus.Posted,
                    TotalAmount: 1500.00m,
                    Currency: "NPR",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddHours(-8),
                    ReversedEntryId: null,
                    Lines:
                    [
                        new(Guid.NewGuid(), rohanId, "Rohan Thapa", LedgerDirection.Credit, 1500.00m),
                        new(Guid.NewGuid(), aaravId, "You (Aarav)", LedgerDirection.Debit, 1500.00m)
                    ])
            ]
        };

        // Group 2: SF Hackathon Weekend (USD, where user owes net money)
        var sfId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var sfAarav = Guid.Parse("f1111111-1111-1111-1111-111111111111");
        var elena = Guid.Parse("f2222222-2222-2222-2222-222222222222");
        var marcus = Guid.Parse("f3333333-3333-3333-3333-333333333333");

        var sfGroup = new GroupStore
        {
            GroupId = sfId,
            Name = "SF Cloud Hackathon",
            Currency = "USD",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-10),
            CurrentUserAccountId = sfAarav,
            Members =
            [
                new MemberRecord { AccountId = sfAarav, DisplayName = "You (Aarav)", Status = AccountStatus.Active, IsCurrentUser = true },
                new MemberRecord { AccountId = elena, DisplayName = "Elena Vance", Status = AccountStatus.Active },
                new MemberRecord { AccountId = marcus, DisplayName = "Marcus Chen", Status = AccountStatus.Active }
            ],
            Entries =
            [
                new JournalEntryDto(
                    EntryId: Guid.NewGuid(),
                    GroupId: sfId,
                    Title: "SoMa Loft Airbnb (2 Nights)",
                    EntryType: EntryType.ExpenseSplit,
                    Status: EntryStatus.Posted,
                    TotalAmount: 540.00m,
                    Currency: "USD",
                    OccurredAtUtc: DateTimeOffset.UtcNow.AddDays(-7),
                    ReversedEntryId: null,
                    Lines:
                    [
                        new(Guid.NewGuid(), elena, "Elena Vance", LedgerDirection.Credit, 540.00m),
                        new(Guid.NewGuid(), sfAarav, "You (Aarav)", LedgerDirection.Debit, 180.00m),
                        new(Guid.NewGuid(), elena, "Elena Vance", LedgerDirection.Debit, 180.00m),
                        new(Guid.NewGuid(), marcus, "Marcus Chen", LedgerDirection.Debit, 180.00m)
                    ])
            ]
        };

        _groups[pokhara.GroupId] = pokhara;
        _groups[sfGroup.GroupId] = sfGroup;
    }

    public async Task<IReadOnlyList<ExpenseGroupSummaryDto>> GetGroupsAsync(CancellationToken ct = default)
    {
        await Task.Delay(250, ct);
        await _gate.WaitAsync(ct);
        try
        {
            return _groups.Values
                .OrderByDescending(g => g.CreatedAtUtc)
                .Select(g =>
                {
                    var balances = ComputeBalances(g);
                    var myBalance = balances.GetValueOrDefault(g.CurrentUserAccountId, 0m);
                    return new ExpenseGroupSummaryDto(
                        g.GroupId,
                        g.Name,
                        g.Currency,
                        g.Members.Count,
                        myBalance,
                        g.CreatedAtUtc);
                })
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<GroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default)
    {
        await Task.Delay(250, ct);
        await _gate.WaitAsync(ct);
        try
        {
            var group = GetGroupOrThrow(groupId);
            return BuildDetailDto(group);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ExpenseGroupSummaryDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        await Task.Delay(350, ct);
        await _gate.WaitAsync(ct);
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/validation",
                    "Invalid Group Name",
                    400,
                    "Group name cannot be empty.",
                    "/api/groups"));
            }

            var groupId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();
            var members = new List<MemberRecord>
            {
                new() { AccountId = currentUserId, DisplayName = "You (Aarav)", Status = AccountStatus.Active, IsCurrentUser = true }
            };

            foreach (var name in request.MemberNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                members.Add(new MemberRecord
                {
                    AccountId = Guid.NewGuid(),
                    DisplayName = name.Trim(),
                    Status = AccountStatus.Active
                });
            }

            var store = new GroupStore
            {
                GroupId = groupId,
                Name = request.Name.Trim(),
                Currency = request.Currency,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                CurrentUserAccountId = currentUserId,
                Members = members
            };

            _groups[groupId] = store;

            return new ExpenseGroupSummaryDto(
                groupId,
                store.Name,
                store.Currency,
                members.Count,
                0m,
                store.CreatedAtUtc);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<JournalEntryDto> CreateExpenseAsync(
        CreateExpenseRequest request,
        Guid idempotencyKey,
        CancellationToken ct = default)
    {
        await Task.Delay(400, ct);
        await _gate.WaitAsync(ct);
        try
        {
            if (!_processedIdempotencyKeys.Add(idempotencyKey))
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/idempotency-conflict",
                    "Duplicate Request",
                    409,
                    "Concurrency Conflict: This Idempotency-Key was already processed.",
                    $"/api/groups/{request.GroupId}/expenses"));
            }

            var group = GetGroupOrThrow(request.GroupId);
            EnsureAccountsActive(group, request.Allocations.Select(a => a.MemberAccountId).Append(request.PaidByAccountId));

            var payer = group.Members.First(m => m.AccountId == request.PaidByAccountId);
            var lines = new List<LedgerLineDto>
            {
                new(Guid.NewGuid(), payer.AccountId, payer.DisplayName, LedgerDirection.Credit, request.TotalAmount)
            };

            foreach (var alloc in request.Allocations.Where(a => a.Amount > 0))
            {
                var member = group.Members.First(m => m.AccountId == alloc.MemberAccountId);
                lines.Add(new LedgerLineDto(Guid.NewGuid(), member.AccountId, member.DisplayName, LedgerDirection.Debit, alloc.Amount));
            }

            var entry = new JournalEntryDto(
                Guid.NewGuid(),
                group.GroupId,
                request.Title.Trim(),
                EntryType.ExpenseSplit,
                EntryStatus.Posted,
                request.TotalAmount,
                group.Currency,
                DateTimeOffset.UtcNow,
                null,
                lines);

            group.Entries.Add(entry);
            return entry;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<JournalEntryDto> RecordSettlementAsync(
        RecordSettlementRequest request,
        Guid idempotencyKey,
        CancellationToken ct = default)
    {
        await Task.Delay(400, ct);
        await _gate.WaitAsync(ct);
        try
        {
            if (!_processedIdempotencyKeys.Add(idempotencyKey))
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/idempotency-conflict",
                    "Duplicate Settlement",
                    409,
                    "Concurrency Conflict: This settlement was already recorded.",
                    $"/api/groups/{request.GroupId}/settlements"));
            }

            var group = GetGroupOrThrow(request.GroupId);
            EnsureAccountsActive(group, [request.PayerAccountId, request.PayeeAccountId]);

            var payer = group.Members.First(m => m.AccountId == request.PayerAccountId);
            var payee = group.Members.First(m => m.AccountId == request.PayeeAccountId);

            var entry = new JournalEntryDto(
                Guid.NewGuid(),
                group.GroupId,
                $"Settlement: {payer.DisplayName} → {payee.DisplayName}",
                EntryType.Settlement,
                EntryStatus.Posted,
                request.Amount,
                group.Currency,
                DateTimeOffset.UtcNow,
                null,
                [
                    new(Guid.NewGuid(), payer.AccountId, payer.DisplayName, LedgerDirection.Credit, request.Amount),
                    new(Guid.NewGuid(), payee.AccountId, payee.DisplayName, LedgerDirection.Debit, request.Amount)
                ]);

            group.Entries.Add(entry);
            return entry;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid groupId,
        Guid entryId,
        Guid idempotencyKey,
        CancellationToken ct = default)
    {
        await Task.Delay(350, ct);
        await _gate.WaitAsync(ct);
        try
        {
            if (!_processedIdempotencyKeys.Add(idempotencyKey))
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/concurrency-conflict",
                    "Concurrency Conflict",
                    409,
                    "Concurrency Conflict: This reversal request was already submitted.",
                    $"/api/groups/{groupId}/entries/{entryId}/reverse"));
            }

            var group = GetGroupOrThrow(groupId);
            var index = group.Entries.FindIndex(e => e.EntryId == entryId);
            if (index < 0)
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/not-found",
                    "Entry Not Found",
                    404,
                    "The requested journal entry no longer exists.",
                    $"/api/groups/{groupId}/entries/{entryId}/reverse"));
            }

            var original = group.Entries[index];
            if (original.Status == EntryStatus.Reversed || original.EntryType == EntryType.Reversal)
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/invalid-state",
                    "Already Reversed",
                    409,
                    "Only posted primary entries can be reversed.",
                    $"/api/groups/{groupId}/entries/{entryId}/reverse"));
            }

            // Triggers RFC 7807 "Account is Frozen" if any participant in this entry is Frozen (e.g. Lakeside Thakali Dinner -> Maya Rai)
            EnsureAccountsActive(group, original.Lines.Select(l => l.AccountId));

            group.Entries[index] = original with { Status = EntryStatus.Reversed };

            var invertedLines = original.Lines
                .Select(l => l with
                {
                    LineId = Guid.NewGuid(),
                    Direction = l.Direction == LedgerDirection.Debit ? LedgerDirection.Credit : LedgerDirection.Debit
                })
                .ToList();

            var reversal = new JournalEntryDto(
                Guid.NewGuid(),
                group.GroupId,
                $"REVERSAL: {original.Title}",
                EntryType.Reversal,
                EntryStatus.Posted,
                original.TotalAmount,
                original.Currency,
                DateTimeOffset.UtcNow,
                original.EntryId,
                invertedLines);

            group.Entries.Add(reversal);
            return reversal;
        }
        finally
        {
            _gate.Release();
        }
    }

    private GroupStore GetGroupOrThrow(Guid groupId)
    {
        if (_groups.TryGetValue(groupId, out var group))
            return group;

        throw new ApiProblemException(new ProblemDetailsDto(
            "https://splitledger.dev/errors/not-found",
            "Group Not Found",
            404,
            $"Expense group '{groupId}' was not found.",
            $"/api/groups/{groupId}"));
    }

    private static void EnsureAccountsActive(GroupStore group, IEnumerable<Guid> accountIds)
    {
        foreach (var id in accountIds.Distinct())
        {
            var member = group.Members.FirstOrDefault(m => m.AccountId == id);
            if (member is null)
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/not-found",
                    "Member Account Not Found",
                    404,
                    "One or more member accounts do not belong to this group.",
                    $"/api/groups/{group.GroupId}"));
            }

            if (member.Status == AccountStatus.Frozen)
            {
                throw new ApiProblemException(new ProblemDetailsDto(
                    "https://splitledger.dev/errors/account-frozen",
                    "Account is Frozen",
                    422,
                    $"Account is Frozen: '{member.DisplayName}' cannot participate in new ledger postings or reversals until unfrozen by an administrator.",
                    $"/api/groups/{group.GroupId}"));
            }
        }
    }

    private static Dictionary<Guid, decimal> ComputeBalances(GroupStore group)
    {
        var balances = group.Members.ToDictionary(m => m.AccountId, _ => 0m);
        foreach (var entry in group.Entries)
        {
            foreach (var line in entry.Lines)
            {
                var delta = line.Direction == LedgerDirection.Credit ? line.Amount : -line.Amount;
                balances[line.AccountId] = balances.GetValueOrDefault(line.AccountId) + delta;
            }
        }
        return balances;
    }

    private static GroupDetailDto BuildDetailDto(GroupStore group)
    {
        var balances = ComputeBalances(group);

        var members = group.Members
            .Select(m => new MemberAccountDto(
                m.AccountId,
                group.GroupId,
                m.DisplayName,
                m.Status,
                balances.GetValueOrDefault(m.AccountId, 0m),
                m.IsCurrentUser))
            .OrderByDescending(m => m.IsCurrentUser)
            .ThenByDescending(m => m.NetBalance)
            .ToList();

        var suggestions = ComputeSuggestedSettlements(members, group.Currency);

        var entries = group.Entries
            .OrderByDescending(e => e.OccurredAtUtc)
            .ToList();

        return new GroupDetailDto(
            group.GroupId,
            group.Name,
            group.Currency,
            group.CurrentUserAccountId,
            members,
            suggestions,
            entries);
    }

    private static List<SuggestedSettlementDto> ComputeSuggestedSettlements(
        IReadOnlyList<MemberAccountDto> members,
        string currency)
    {
        var debtors = members
            .Where(m => m.NetBalance < -0.009m)
            .Select(m => (Member: m, Remaining: Math.Abs(m.NetBalance)))
            .OrderByDescending(x => x.Remaining)
            .ToList();

        var creditors = members
            .Where(m => m.NetBalance > 0.009m)
            .Select(m => (Member: m, Remaining: m.NetBalance))
            .OrderByDescending(x => x.Remaining)
            .ToList();

        var results = new List<SuggestedSettlementDto>();
        int d = 0, c = 0;

        while (d < debtors.Count && c < creditors.Count)
        {
            var debtor = debtors[d];
            var creditor = creditors[c];
            var amount = Math.Round(Math.Min(debtor.Remaining, creditor.Remaining), 2);

            if (amount > 0m)
            {
                results.Add(new SuggestedSettlementDto(
                    debtor.Member.AccountId,
                    debtor.Member.DisplayName,
                    creditor.Member.AccountId,
                    creditor.Member.DisplayName,
                    amount,
                    currency));
            }

            debtors[d] = (debtor.Member, debtor.Remaining - amount);
            creditors[c] = (creditor.Member, creditor.Remaining - amount);

            if (debtors[d].Remaining <= 0.009m) d++;
            if (creditors[c].Remaining <= 0.009m) c++;
        }

        return results;
    }
}