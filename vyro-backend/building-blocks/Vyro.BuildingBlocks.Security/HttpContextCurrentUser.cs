using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Vyro.BuildingBlocks.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    string? Username { get; }
    string? Role { get; }
    bool IsModerator { get; }
}

public sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Username => Principal?.FindFirstValue(ClaimTypes.Name)
                               ?? Principal?.FindFirstValue("unique_name");

    public string? Role => Principal?.FindFirstValue("role")
                           ?? Principal?.FindFirstValue(ClaimTypes.Role);

    public bool IsModerator => string.Equals(Role, "Moderator", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
}
