using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Security;
using Vyro.Modules.Identity.Domain;
using Vyro.Modules.Identity.Infrastructure;

namespace Vyro.Modules.Identity.Application;

public sealed record RegisterRequest(string Email, string Username, string Password, string DisplayName, string? DeviceName = null);
public sealed record LoginRequest(string EmailOrUsername, string Password, string? DeviceName = null);
public sealed record RefreshTokenRequest(string RefreshToken, string? DeviceName = null);
public sealed record LogoutRequest(string RefreshToken);
public sealed record UpdateProfileRequest(string? DisplayName, string? Bio);
public sealed record PasswordResetRequestDto(string Email);
public sealed record PasswordResetConfirmDto(string Token, string NewPassword);
public sealed record VerifyEmailRequest(string Token);

public sealed record UserDto(
    Guid Id,
    string Email,
    string Username,
    string DisplayName,
    string? Bio,
    string Role,
    bool EmailVerified,
    DateTimeOffset CreatedAtUtc);

public sealed record AuthResponseDto(
    UserDto User,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    string? EmailVerificationTokenDev = null);

public sealed record UserSessionDto(
    Guid Id,
    string DeviceName,
    string? IpAddress,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastSeenAtUtc,
    bool IsActive);

public sealed partial class IdentityService(
    IdentityDbContext db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IClock clock)
{
    [GeneratedRegex(@"^[a-zA-Z0-9._-]{3,32}$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequest req, string? ipAddress, CancellationToken ct)
    {
        var email = req.Email?.Trim() ?? string.Empty;
        var username = req.Username?.Trim() ?? string.Empty;
        var displayName = string.IsNullOrWhiteSpace(req.DisplayName) ? username : req.DisplayName.Trim();

        if (!EmailRegex().IsMatch(email))
            return Result.Failure<AuthResponseDto>(Error.Validation("auth.invalid_email", "A valid email address is required."));
        if (!UsernameRegex().IsMatch(username))
            return Result.Failure<AuthResponseDto>(Error.Validation("auth.invalid_username", "Username must be 3-32 chars (letters, digits, ., _, -)."));
        if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 8)
            return Result.Failure<AuthResponseDto>(Error.Validation("auth.weak_password", "Password must be at least 8 characters."));
        if (displayName.Length > 100)
            return Result.Failure<AuthResponseDto>(Error.Validation("auth.invalid_display_name", "Display name cannot exceed 100 characters."));

        var normEmail = email.ToUpperInvariant();
        var normUsername = username.ToUpperInvariant();

        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normEmail, ct))
            return Result.Failure<AuthResponseDto>(Error.Conflict("auth.email_taken", "An account with this email already exists."));
        if (await db.Users.AnyAsync(u => u.NormalizedUsername == normUsername, ct))
            return Result.Failure<AuthResponseDto>(Error.Conflict("auth.username_taken", "This username is already taken."));

        var now = clock.UtcNow;
        var user = new User
        {
            Email = email,
            NormalizedEmail = normEmail,
            Username = username,
            NormalizedUsername = normUsername,
            PasswordHash = passwordHasher.Hash(req.Password),
            DisplayName = displayName,
            Role = "User",
            EmailVerified = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var familyId = Guid.NewGuid();
        var pair = tokenService.IssueTokenPair(user.Id, user.Email, user.Username, user.Role);
        var deviceName = string.IsNullOrWhiteSpace(req.DeviceName) ? "Android / Web" : req.DeviceName.Trim()[..Math.Min(120, req.DeviceName.Trim().Length)];

        db.Users.Add(user);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = pair.RefreshTokenHash,
            FamilyId = familyId,
            ExpiresAtUtc = pair.RefreshTokenExpiresAtUtc,
            DeviceName = deviceName
        });
        db.UserSessions.Add(new UserSession
        {
            UserId = user.Id,
            RefreshTokenFamilyId = familyId,
            DeviceName = deviceName,
            IpAddress = ipAddress,
            CreatedAtUtc = now,
            LastSeenAtUtc = now
        });

        var verifyRaw = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = user.Id,
            TokenHash = tokenService.HashRefreshToken(verifyRaw),
            ExpiresAtUtc = now.AddHours(24)
        });

        await db.SaveChangesAsync(ct);

        return Result.Success(new AuthResponseDto(
            ToDto(user),
            pair.AccessToken,
            pair.AccessTokenExpiresAtUtc,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAtUtc,
            EmailVerificationTokenDev: verifyRaw));
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequest req, string? ipAddress, CancellationToken ct)
    {
        var identifier = req.EmailOrUsername?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(req.Password))
            return Result.Failure<AuthResponseDto>(Error.Unauthorized("auth.invalid_credentials", "Invalid credentials."));

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.NormalizedEmail == identifier || u.NormalizedUsername == identifier, ct);

        if (user is null || !passwordHasher.Verify(req.Password, user.PasswordHash))
            return Result.Failure<AuthResponseDto>(Error.Unauthorized("auth.invalid_credentials", "Invalid credentials."));

        if (user.IsSuspended)
            return Result.Failure<AuthResponseDto>(Error.Forbidden("auth.account_suspended", "This account is suspended."));

        var now = clock.UtcNow;
        var familyId = Guid.NewGuid();
        var pair = tokenService.IssueTokenPair(user.Id, user.Email, user.Username, user.Role);
        var deviceName = string.IsNullOrWhiteSpace(req.DeviceName) ? "Android / Web" : req.DeviceName.Trim()[..Math.Min(120, req.DeviceName.Trim().Length)];

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = pair.RefreshTokenHash,
            FamilyId = familyId,
            ExpiresAtUtc = pair.RefreshTokenExpiresAtUtc,
            DeviceName = deviceName
        });
        db.UserSessions.Add(new UserSession
        {
            UserId = user.Id,
            RefreshTokenFamilyId = familyId,
            DeviceName = deviceName,
            IpAddress = ipAddress,
            CreatedAtUtc = now,
            LastSeenAtUtc = now
        });

        await db.SaveChangesAsync(ct);

        return Result.Success(new AuthResponseDto(
            ToDto(user),
            pair.AccessToken,
            pair.AccessTokenExpiresAtUtc,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAtUtc));
    }

    public async Task<Result<AuthResponseDto>> RefreshAsync(RefreshTokenRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.RefreshToken))
            return Result.Failure<AuthResponseDto>(Error.Unauthorized("auth.invalid_refresh_token", "Refresh token is required."));

        var hash = tokenService.HashRefreshToken(req.RefreshToken.Trim());
        var existing = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing?.User is null)
            return Result.Failure<AuthResponseDto>(Error.Unauthorized("auth.invalid_refresh_token", "Invalid refresh token."));

        var now = clock.UtcNow;

        // Reuse detection: revoked token presented again -> revoke entire family & linked sessions immediately
        if (existing.RevokedAtUtc is not null)
        {
            var familyTokens = await db.RefreshTokens
                .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAtUtc == null)
                .ToListAsync(ct);
            foreach (var token in familyTokens)
                token.RevokedAtUtc = now;

            var session = await db.UserSessions
                .FirstOrDefaultAsync(s => s.RefreshTokenFamilyId == existing.FamilyId, ct);
            if (session is not null)
                session.RevokedAtUtc = now;

            await db.SaveChangesAsync(ct);
            return Result.Failure<AuthResponseDto>(
                Error.Unauthorized("auth.refresh_token_reuse", "Refresh token reuse detected. Session family revoked."));
        }

        if (existing.ExpiresAtUtc <= now)
            return Result.Failure<AuthResponseDto>(Error.Unauthorized("auth.refresh_token_expired", "Refresh token expired."));

        if (existing.User.IsSuspended)
            return Result.Failure<AuthResponseDto>(Error.Forbidden("auth.account_suspended", "This account is suspended."));

        var pair = tokenService.IssueTokenPair(
            existing.User.Id, existing.User.Email, existing.User.Username, existing.User.Role);

        var nextToken = new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = pair.RefreshTokenHash,
            FamilyId = existing.FamilyId,
            ExpiresAtUtc = pair.RefreshTokenExpiresAtUtc,
            DeviceName = string.IsNullOrWhiteSpace(req.DeviceName) ? existing.DeviceName : req.DeviceName.Trim()
        };

        existing.RevokedAtUtc = now;
        existing.ReplacedByTokenId = nextToken.Id;

        var activeSession = await db.UserSessions
            .FirstOrDefaultAsync(s => s.RefreshTokenFamilyId == existing.FamilyId, ct);
        if (activeSession is not null)
            activeSession.LastSeenAtUtc = now;

        db.RefreshTokens.Add(nextToken);
        await db.SaveChangesAsync(ct);

        return Result.Success(new AuthResponseDto(
            ToDto(existing.User),
            pair.AccessToken,
            pair.AccessTokenExpiresAtUtc,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAtUtc));
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return Result.Success();

        var hash = tokenService.HashRefreshToken(refreshToken.Trim());
        var existing = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (existing is null) return Result.Success();

        var now = clock.UtcNow;
        var familyTokens = await db.RefreshTokens
            .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAtUtc == null)
            .ToListAsync(ct);
        foreach (var t in familyTokens)
            t.RevokedAtUtc = now;

        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.RefreshTokenFamilyId == existing.FamilyId, ct);
        if (session is not null)
            session.RevokedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<UserDto>> GetMeAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        return user is null
            ? Result.Failure<UserDto>(Error.NotFound("user.not_found", "User not found."))
            : Result.Success(ToDto(user));
    }

    public async Task<Result<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest req, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return Result.Failure<UserDto>(Error.NotFound("user.not_found", "User not found."));

        if (req.DisplayName is not null)
        {
            var trimmed = req.DisplayName.Trim();
            if (trimmed.Length is < 1 or > 100)
                return Result.Failure<UserDto>(Error.Validation("user.invalid_display_name", "Display name must be 1-100 characters."));
            user.DisplayName = trimmed;
        }

        if (req.Bio is not null)
        {
            var trimmedBio = req.Bio.Trim();
            if (trimmedBio.Length > 500)
                return Result.Failure<UserDto>(Error.Validation("user.invalid_bio", "Bio cannot exceed 500 characters."));
            user.Bio = trimmedBio;
        }

        await db.SaveChangesAsync(ct);
        return Result.Success(ToDto(user));
    }

    public async Task<IReadOnlyList<UserSessionDto>> GetSessionsAsync(Guid userId, CancellationToken ct)
    {
        return await db.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.LastSeenAtUtc)
            .Select(s => new UserSessionDto(
                s.Id,
                s.DeviceName,
                s.IpAddress,
                s.CreatedAtUtc,
                s.LastSeenAtUtc,
                s.RevokedAtUtc == null))
            .ToListAsync(ct);
    }

    public async Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);
        if (session is null)
            return Result.Failure(Error.NotFound("session.not_found", "Session not found."));

        var now = clock.UtcNow;
        session.RevokedAtUtc = now;

        var tokens = await db.RefreshTokens
            .Where(t => t.FamilyId == session.RefreshTokenFamilyId && t.RevokedAtUtc == null)
            .ToListAsync(ct);
        foreach (var t in tokens)
            t.RevokedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<string?>> RequestPasswordResetAsync(PasswordResetRequestDto req, CancellationToken ct)
    {
        var norm = req.Email?.Trim().ToUpperInvariant() ?? string.Empty;
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == norm, ct);
        if (user is null)
            return Result.Success<string?>(null);

        var raw = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = tokenService.HashRefreshToken(raw),
            ExpiresAtUtc = clock.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync(ct);
        return Result.Success<string?>(raw);
    }

    public async Task<Result> ConfirmPasswordResetAsync(PasswordResetConfirmDto req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Token) || string.IsNullOrEmpty(req.NewPassword) || req.NewPassword.Length < 8)
            return Result.Failure(Error.Validation("auth.invalid_reset", "Valid token and password (min 8 chars) required."));

        var hash = tokenService.HashRefreshToken(req.Token.Trim());
        var token = await db.PasswordResetTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        var now = clock.UtcNow;
        if (token is null || token.UsedAtUtc is not null || token.ExpiresAtUtc <= now)
            return Result.Failure(Error.Validation("auth.invalid_reset_token", "Reset token is invalid or expired."));

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return Result.Failure(Error.NotFound("user.not_found", "User not found."));

        user.PasswordHash = passwordHasher.Hash(req.NewPassword);
        token.UsedAtUtc = now;

        // Revoke all existing sessions on password reset
        var activeTokens = await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var t in activeTokens) t.RevokedAtUtc = now;
        var activeSessions = await db.UserSessions.Where(s => s.UserId == user.Id && s.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var s in activeSessions) s.RevokedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> VerifyEmailAsync(VerifyEmailRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Token))
            return Result.Failure(Error.Validation("auth.invalid_token", "Verification token required."));

        var hash = tokenService.HashRefreshToken(req.Token.Trim());
        var token = await db.EmailVerificationTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || token.VerifiedAtUtc is not null || token.ExpiresAtUtc <= clock.UtcNow)
            return Result.Failure(Error.Validation("auth.invalid_verification_token", "Verification token invalid or expired."));

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return Result.Failure(Error.NotFound("user.not_found", "User not found."));

        user.EmailVerified = true;
        token.VerifiedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static UserDto ToDto(User u) => new(
        u.Id, u.Email, u.Username, u.DisplayName, u.Bio, u.Role, u.EmailVerified, u.CreatedAtUtc);
}
