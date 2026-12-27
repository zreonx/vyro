using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using Vyro.BuildingBlocks.Abstractions;
using Vyro.BuildingBlocks.Security;
using Xunit;

namespace Vyro.UnitTests;

public sealed class ResultTests
{
    [Fact]
    public void Success_WithValue_ExposesValue()
    {
        var result = Result.Success("vyro");
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
        Assert.Equal("vyro", result.Value);
    }

    [Fact]
    public void Failure_AccessingValue_Throws()
    {
        var result = Result.Failure<string>(Error.NotFound("video.not_found", "Video not found."));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void PagedResponse_Empty_HasZeroItemsAndNoNextCursor()
    {
        var page = PagedResponse<int>.Empty(15);
        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
        Assert.False(page.HasMore);
        Assert.Equal(15, page.PageSize);
    }
}

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ProducesUniqueSaltedHashes_AndVerifiesCorrectPassword()
    {
        const string password = "CorrectHorseBatteryStaple!2026";
        var hash1 = _hasher.Hash(password);
        var hash2 = _hasher.Hash(password);

        Assert.NotEqual(hash1, hash2);
        Assert.StartsWith("pbkdf2-sha512$", hash1);
        Assert.True(_hasher.Verify(password, hash1));
        Assert.True(_hasher.Verify(password, hash2));
    }

    [Fact]
    public void Verify_RejectsWrongPasswordAndMalformedHash()
    {
        var hash = _hasher.Hash("ValidPassword123!");
        Assert.False(_hasher.Verify("WrongPassword123!", hash));
        Assert.False(_hasher.Verify("ValidPassword123!", "not-a-valid-hash"));
        Assert.False(_hasher.Verify("", hash));
    }
}

public sealed class JwtTokenServiceTests
{
    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    [Fact]
    public void IssueTokenPair_GeneratesValidJwtAndHashedRefreshToken()
    {
        var now = new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
        var options = Options.Create(new JwtOptions
        {
            Issuer = "vyro-api",
            Audience = "vyro-clients",
            SigningKey = "unit-test-signing-key-with-more-than-32-characters",
            AccessTokenLifetimeMinutes = 15,
            RefreshTokenLifetimeDays = 30
        });

        var service = new JwtTokenService(options, new FixedClock(now));
        var userId = Guid.NewGuid();

        var pair = service.IssueTokenPair(userId, "creator@vyro.app", "creator");

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(pair.AccessToken);
        Assert.Equal("vyro-api", parsed.Issuer);
        Assert.Contains("vyro-clients", parsed.Audiences);
        Assert.Equal(userId.ToString(), parsed.Subject);
        Assert.Equal(now.AddMinutes(15), pair.AccessTokenExpiresAtUtc);
        Assert.Equal(now.AddDays(30), pair.RefreshTokenExpiresAtUtc);
        Assert.NotEqual(pair.RefreshToken, pair.RefreshTokenHash);
        Assert.Equal(64, pair.RefreshTokenHash.Length);
        Assert.Equal(service.HashRefreshToken(pair.RefreshToken), pair.RefreshTokenHash);
    }

    [Fact]
    public void IssueTokenPair_ShortSigningKey_Throws()
    {
        var options = Options.Create(new JwtOptions { SigningKey = "too-short" });
        var service = new JwtTokenService(options, new SystemClock());

        Assert.Throws<InvalidOperationException>(() =>
            service.IssueTokenPair(Guid.NewGuid(), "a@b.c", "user"));
    }
}
