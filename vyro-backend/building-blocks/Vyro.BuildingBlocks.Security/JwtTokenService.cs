using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Vyro.BuildingBlocks.Abstractions;

namespace Vyro.BuildingBlocks.Security;

public sealed record TokenPair(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    string RefreshTokenHash,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public interface ITokenService
{
    TokenPair IssueTokenPair(Guid userId, string email, string username, string role = "User");
    string HashRefreshToken(string refreshToken);
    string CreateScopedUploadToken(Guid sessionId, Guid userId, DateTimeOffset expiresAtUtc);
    bool ValidateScopedUploadToken(Guid sessionId, string token);
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public TokenPair IssueTokenPair(Guid userId, string email, string username, string role = "User")
    {
        if (string.IsNullOrEmpty(_options.SigningKey) || _options.SigningKey.Length < JwtOptions.MinimumSigningKeyLength)
        {
            throw new InvalidOperationException(
                $"JWT SigningKey must be at least {JwtOptions.MinimumSigningKeyLength} characters.");
        }

        var now = clock.UtcNow;
        var accessExpires = now.AddMinutes(_options.AccessTokenLifetimeMinutes);
        var refreshExpires = now.AddDays(_options.RefreshTokenLifetimeDays);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim("role", role),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessExpires.UtcDateTime,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        var refreshBytes = RandomNumberGenerator.GetBytes(64);
        var refreshToken = Convert.ToBase64String(refreshBytes);
        var refreshHash = HashRefreshToken(refreshToken);

        return new TokenPair(accessToken, accessExpires, refreshToken, refreshHash, refreshExpires);
    }

    public string HashRefreshToken(string refreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexStringLower(bytes);
    }

    public string CreateScopedUploadToken(Guid sessionId, Guid userId, DateTimeOffset expiresAtUtc)
    {
        var payload = $"{sessionId:N}.{userId:N}.{expiresAtUtc.ToUnixTimeSeconds()}";
        var sig = ComputeHmac(payload);
        return $"{payload}.{sig}";
    }

    public bool ValidateScopedUploadToken(Guid sessionId, string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var parts = token.Split('.');
        if (parts.Length != 4) return false;
        if (!Guid.TryParseExact(parts[0], "N", out var tokenSessionId) || tokenSessionId != sessionId) return false;
        if (!long.TryParse(parts[2], out var expUnix)) return false;
        if (DateTimeOffset.FromUnixTimeSeconds(expUnix) < clock.UtcNow) return false;

        var payload = $"{parts[0]}.{parts[1]}.{parts[2]}";
        var expected = ComputeHmac(payload);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(parts[3]),
            Encoding.UTF8.GetBytes(expected));
    }

    private string ComputeHmac(string payload)
    {
        var key = Encoding.UTF8.GetBytes(
            string.IsNullOrEmpty(_options.SigningKey)
                ? "vyro-local-ephemeral-dev-key-do-not-use-in-prod-0123456789"
                : _options.SigningKey);
        var mac = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexStringLower(mac);
    }
}
