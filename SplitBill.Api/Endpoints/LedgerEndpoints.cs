using Microsoft.AspNetCore.Mvc;
using SplitBill.Application.DTOs;
using SplitBill.Application.Services;

namespace SplitBill.Api.Endpoints;

internal static class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/groups/{groupId:guid}").WithTags("Ledger");

        group.MapGet("/journal", async (Guid groupId, LedgerService service, CancellationToken ct) =>
        {
            var entries = await service.GetJournalAsync(groupId, ct);
            return Results.Ok(entries);
        })
        .Produces<IReadOnlyList<JournalEntryDto>>(StatusCodes.Status200OK);

        group.MapPost("/expenses", async (
            Guid groupId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            CreateExpenseRequest request,
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.PostExpenseAsync(groupId, request, idempotencyKey, ct);
            // LEARN: Return 200 OK on idempotent replay and 201 Created on initial creation
            // so clients & telemetry can distinguish a retry from a fresh write.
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
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.PostSettlementAsync(groupId, request, idempotencyKey, ct);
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
            LedgerService service,
            CancellationToken ct) =>
        {
            var result = await service.ReverseJournalEntryAsync(groupId, journalEntryId, idempotencyKey, ct);
            return result.WasReplayed
                ? Results.Ok(result.Value)
                : Results.Created($"/api/groups/{groupId}/journal/{result.Value.JournalEntryId}", result.Value);
        })
        .Produces<JournalEntryDto>(StatusCodes.Status201Created)
        .Produces<JournalEntryDto>(StatusCodes.Status200OK);

        return routes;
    }
}