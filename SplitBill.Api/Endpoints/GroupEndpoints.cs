using SplitBill.Application.DTOs;
using SplitBill.Application.Services;

namespace SplitBill.Api.Endpoints;

internal static class GroupEndpoints
{
    public static IEndpointRouteBuilder MapGroupEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/groups").WithTags("Groups");

        group.MapPost("/", async (CreateGroupRequest request, GroupService service, CancellationToken ct) =>
        {
            var created = await service.CreateGroupAsync(request, ct);
            return Results.Created($"/api/groups/{created.GroupId}", created);
        })
        .Produces<ExpenseGroupDto>(StatusCodes.Status201Created);

        group.MapGet("/", async (GroupService service, CancellationToken ct) =>
        {
            var groups = await service.ListGroupsAsync(ct);
            return Results.Ok(groups);
        })
        .Produces<IReadOnlyList<ExpenseGroupDto>>(StatusCodes.Status200OK);

        group.MapGet("/{groupId:guid}", async (Guid groupId, GroupService service, CancellationToken ct) =>
        {
            var detail = await service.GetGroupDetailAsync(groupId, ct);
            return Results.Ok(detail);
        })
        .Produces<ExpenseGroupDetailDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/members", async (Guid groupId, AddMemberRequest request, GroupService service, CancellationToken ct) =>
        {
            var member = await service.AddMemberAsync(groupId, request, ct);
            return Results.Created($"/api/groups/{groupId}/members/{member.AccountId}", member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status201Created);

        group.MapPost("/{groupId:guid}/members/{accountId:guid}/freeze", async (Guid groupId, Guid accountId, GroupService service, CancellationToken ct) =>
        {
            var member = await service.FreezeMemberAsync(groupId, accountId, ct);
            return Results.Ok(member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/members/{accountId:guid}/unfreeze", async (Guid groupId, Guid accountId, GroupService service, CancellationToken ct) =>
        {
            var member = await service.UnfreezeMemberAsync(groupId, accountId, ct);
            return Results.Ok(member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/archive", async (Guid groupId, GroupService service, CancellationToken ct) =>
        {
            var archived = await service.ArchiveGroupAsync(groupId, ct);
            return Results.Ok(archived);
        })
        .Produces<ExpenseGroupDto>(StatusCodes.Status200OK);

        return routes;
    }
}