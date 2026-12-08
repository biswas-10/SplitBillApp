using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SplitBill.Api.Auth;
using SplitBill.Application.DTOs;
using SplitBill.Application.Services;

namespace SplitBill.Api.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").WithTags("Auth");

        group.MapGet("/check-username", [AllowAnonymous] async (
            string? username,
            AuthService service,
            CancellationToken ct) =>
        {
            var result = await service.CheckUsernameAsync(username, ct);
            return Results.Ok(result);
        })
        .Produces<UsernameCheckDto>(StatusCodes.Status200OK);

        group.MapGet("/username-available", [AllowAnonymous] async (
            string? username,
            AuthService service,
            CancellationToken ct) =>
        {
            var result = await service.CheckUsernameAvailabilityAsync(username, ct);
            return Results.Ok(result);
        })
        .Produces<UsernameAvailabilityDto>(StatusCodes.Status200OK);

        group.MapPost("/register", [AllowAnonymous] async (
            RegisterRequest request,
            AuthService service,
            CancellationToken ct) =>
        {
            var auth = await service.RegisterAsync(request, ct);
            return Results.Created("/api/auth/me", auth);
        })
        .Produces<AuthResponse>(StatusCodes.Status201Created);

        group.MapPost("/login", [AllowAnonymous] async (
            LoginRequest request,
            AuthService service,
            CancellationToken ct) =>
        {
            var auth = await service.LoginAsync(request, ct);
            return Results.Ok(auth);
        })
        .Produces<AuthResponse>(StatusCodes.Status200OK);

        group.MapPut("/username", [Authorize] async (
            ChangeUsernameRequest request,
            ClaimsPrincipal user,
            AuthService service,
            CancellationToken ct) =>
        {
            var updated = await service.ChangeUsernameAsync(user.GetRequiredUserId(), request, ct);
            return Results.Ok(updated);
        })
        .Produces<AuthResponse>(StatusCodes.Status200OK);

        group.MapGet("/me", [Authorize] async (
            ClaimsPrincipal user,
            AuthService service,
            CancellationToken ct) =>
        {
            var profile = await service.GetCurrentUserAsync(user.GetRequiredUserId(), ct);
            return Results.Ok(profile);
        })
        .Produces<UserProfileDto>(StatusCodes.Status200OK);

        return routes;
    }
}
