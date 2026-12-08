using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SplitBill.Api.Auth;
using SplitBill.Application.DTOs;
using SplitBill.Application.Services;

namespace SplitBill.Api.Endpoints;

internal static class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/groups/{groupId:guid}")
            .WithTags("Ledger")
            .RequireAuthorization();

        group.MapGet("/journal", async (
            Guid groupId,
            ClaimsPrincipal user,
            LedgerService service,
            CancellationToken ct) =>
        {
            var entries = await service.GetJournalAsync(groupId, user.GetRequiredUserId(), ct);
            return Results.Ok(entries);
        })
        .Produces<IReadOnlyList<JournalEntryDto>>(StatusCodes.Status200OK);

        group.MapPost("/expenses", async (
            Guid groupId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            CreateExpenseRequest request,
            ClaimsPrincipal user,
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.PostExpenseAsync(
                groupId,
                request,
                idempotencyKey,
                user.GetRequiredUserId(),
                user.GetRequiredUsername(),
                ct);

            return result.WasReplayed
                ? Results.Ok(result.Value)
                : Results.Created($"/api/groups/{groupId}/journal/{result.Value.JournalEntryId}", result.Value);
        })
        .Produces<JournalEntryDto>(StatusCodes.Status201Created)
        .Produces<JournalEntryDto>(StatusCodes.Status200OK);

        group.MapPost("/settlements", async (
            Guid groupId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            RecordSettlementRequest request,
            ClaimsPrincipal user,
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.PostSettlementAsync(
                groupId,
                request,
                idempotencyKey,
                user.GetRequiredUserId(),
                user.GetRequiredUsername(),
                ct);

            return result.WasReplayed
                ? Results.Ok(result.Value)
                : Results.Created($"/api/groups/{groupId}/journal/{result.Value.JournalEntryId}", result.Value);
        })
        .Produces<JournalEntryDto>(StatusCodes.Status201Created)
        .Produces<JournalEntryDto>(StatusCodes.Status200OK);

        group.MapPost("/journal/{journalEntryId:guid}/reverse", async (
            Guid groupId,
            Guid journalEntryId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ClaimsPrincipal user,
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.ReverseJournalEntryAsync(
                groupId,
                journalEntryId,
                idempotencyKey,
                user.GetRequiredUserId(),
                user.GetRequiredUsername(),
                ct);

            return result.WasReplayed
                ? Results.Ok(result.Value)
                : Results.Created($"/api/groups/{groupId}/journal/{result.Value.JournalEntryId}", result.Value);
        })
        .Produces<JournalEntryDto>(StatusCodes.Status201Created)
        .Produces<JournalEntryDto>(StatusCodes.Status200OK);

        return routes;
    }
}
