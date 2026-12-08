using System.Security.Claims;
using SplitBill.Api.Auth;
using SplitBill.Application.DTOs;
using SplitBill.Application.Services;

namespace SplitBill.Api.Endpoints;

internal static class GroupEndpoints
{
    public static IEndpointRouteBuilder MapGroupEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/groups")
            .WithTags("Groups")
            .RequireAuthorization();

        group.MapPost("/", async (
            CreateGroupRequest request,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateGroupForUserAsync(user.GetRequiredUserId(), request, ct);
            return Results.Created($"/api/groups/{created.GroupId}", created);
        })
        .Produces<ExpenseGroupDto>(StatusCodes.Status201Created);

        group.MapGet("/", async (
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var groups = await service.ListGroupsForUserAsync(user.GetRequiredUserId(), ct);
            return Results.Ok(groups);
        })
        .Produces<IReadOnlyList<ExpenseGroupDto>>(StatusCodes.Status200OK);

        group.MapGet("/{groupId:guid}", async (
            Guid groupId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var detail = await service.GetGroupDetailAsync(groupId, user.GetRequiredUserId(), ct);
            return Results.Ok(detail);
        })
        .Produces<ExpenseGroupDetailDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/members", async (
            Guid groupId,
            AddMemberRequest request,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var member = await service.InviteMemberAsync(groupId, user.GetRequiredUserId(), request, ct);
            return Results.Created($"/api/groups/{groupId}/members/{member.AccountId}", member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status201Created);

        group.MapPost("/{groupId:guid}/members/{accountId:guid}/freeze", async (
            Guid groupId,
            Guid accountId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var member = await service.FreezeMemberAsync(groupId, accountId, user.GetRequiredUserId(), ct);
            return Results.Ok(member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/members/{accountId:guid}/unfreeze", async (
            Guid groupId,
            Guid accountId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var member = await service.UnfreezeMemberAsync(groupId, accountId, user.GetRequiredUserId(), ct);
            return Results.Ok(member);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        group.MapPost("/{groupId:guid}/archive", async (
            Guid groupId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var archived = await service.ArchiveGroupAsync(groupId, user.GetRequiredUserId(), ct);
            return Results.Ok(archived);
        })
        .Produces<ExpenseGroupDto>(StatusCodes.Status200OK);

        var invitations = routes.MapGroup("/api/invitations")
            .WithTags("Invitations")
            .RequireAuthorization();

        invitations.MapGet("/pending", async (
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var pending = await service.GetPendingInvitationsAsync(user.GetRequiredUserId(), ct);
            return Results.Ok(pending);
        })
        .Produces<IReadOnlyList<PendingInvitationDto>>(StatusCodes.Status200OK);

        invitations.MapPost("/{groupId:guid}/accept", async (
            Guid groupId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var accepted = await service.AcceptInvitationAsync(groupId, user.GetRequiredUserId(), ct);
            return Results.Ok(accepted);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        invitations.MapPost("/{groupId:guid}/decline", async (
            Guid groupId,
            ClaimsPrincipal user,
            GroupService service,
            CancellationToken ct) =>
        {
            var declined = await service.DeclineInvitationAsync(groupId, user.GetRequiredUserId(), ct);
            return Results.Ok(declined);
        })
        .Produces<MemberAccountDto>(StatusCodes.Status200OK);

        return routes;
    }
}
