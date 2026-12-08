using SplitBill.Application.Abstractions.Auth;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.DTOs;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;

namespace SplitBill.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IGroupRepository groupRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasherService passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    TimeProvider timeProvider)
{
    public async Task<UsernameAvailabilityDto> CheckUsernameAvailabilityAsync(
        string? username,
        CancellationToken ct = default)
    {
        if (!UserAccount.TryNormalizeUsername(username, out var normalized))
        {
            return new UsernameAvailabilityDto(username?.Trim().ToLowerInvariant() ?? string.Empty, false);
        }

        var exists = await userRepository.ExistsByUsernameAsync(normalized, ct);
        return new UsernameAvailabilityDto(normalized, !exists);
    }

    public async Task<UsernameCheckDto> CheckUsernameAsync(string? username, CancellationToken ct = default)
    {
        var res = await CheckUsernameAvailabilityAsync(username, ct);
        return new UsernameCheckDto(res.Username, res.IsAvailable);
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new RequestValidationException(
                "WEAK_PASSWORD",
                "Password must be at least 6 characters long.");
        }

        var normalizedUsername = UserAccount.NormalizeUsername(request.Username);
        var effectiveDisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? normalizedUsername
            : request.DisplayName.Trim();

        var (phoneCode, phoneNumber) = UserAccount.NormalizeOptionalPhone(
            request.PhoneCountryCode,
            request.PhoneNumber);

        if (await userRepository.ExistsByUsernameAsync(normalizedUsername, ct))
        {
            throw new DuplicateUsernameException(normalizedUsername);
        }

        if (phoneCode is not null && phoneNumber is not null &&
            await userRepository.ExistsByPhoneAsync(phoneCode, phoneNumber, ct))
        {
            throw new DuplicatePhoneNumberException($"{phoneCode}{phoneNumber}");
        }

        var user = UserAccount.Create(
            normalizedUsername,
            effectiveDisplayName,
            "PENDING_HASH",
            timeProvider,
            phoneCode,
            phoneNumber);

        var hash = passwordHasher.HashPassword(user, request.Password);
        user = UserAccount.Create(
            normalizedUsername,
            effectiveDisplayName,
            hash,
            timeProvider,
            phoneCode,
            phoneNumber);

        await userRepository.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var token = jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(user.UserId, user.Username, user.DisplayName, token.AccessToken, token.ExpiresAtUtc);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!UserAccount.TryNormalizeUsername(request.Username, out var normalizedUsername) ||
            string.IsNullOrEmpty(request.Password))
        {
            throw new InvalidCredentialsException();
        }

        var user = await userRepository.GetByUsernameAsync(normalizedUsername, ct);
        if (user is null)
        {
            throw new InvalidCredentialsException();
        }

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password, out _))
        {
            throw new InvalidCredentialsException();
        }

        var token = jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(user.UserId, user.Username, user.DisplayName, token.AccessToken, token.ExpiresAtUtc);
    }

    public async Task<AuthResponse> ChangeUsernameAsync(
        Guid userId,
        ChangeUsernameRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedNew = UserAccount.NormalizeUsername(request.NewUsername);

        var updatedUser = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var user = await userRepository.GetByIdAsync(userId, token)
                ?? throw new NotFoundException("UserAccount", userId, "USER_NOT_FOUND");

            if (string.Equals(user.Username, normalizedNew, StringComparison.Ordinal))
            {
                return user;
            }

            if (await userRepository.ExistsByUsernameAsync(normalizedNew, token))
            {
                throw new DuplicateUsernameException(normalizedNew);
            }

            user.ChangeUsername(normalizedNew);
            await unitOfWork.SaveChangesAsync(token);
            await groupRepository.UpdateMemberUsernameAsync(userId, normalizedNew, token);
            return user;
        }, ct);

        var jwt = jwtTokenGenerator.GenerateToken(updatedUser);
        return new AuthResponse(
            updatedUser.UserId,
            updatedUser.Username,
            updatedUser.DisplayName,
            jwt.AccessToken,
            jwt.ExpiresAtUtc);
    }

    public async Task<UserProfileDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepository.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("UserAccount", userId, "USER_NOT_FOUND");

        return user.ToDto();
    }
}
