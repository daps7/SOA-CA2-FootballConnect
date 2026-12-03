using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using FootballConnect.Client.DTOs;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace FootballConnect.Client.Authentication;

public sealed class UserSessionStore(IMemoryCache cache)
{
    internal const string SessionIdClaim = "SessionId";

    public string CreateSession(AuthResponseDto user)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set($"session:{id}", user, new DateTimeOffset(user.Expiration.ToUniversalTime()));
        return id;
    }

    public AuthResponseDto? GetSession(string? id)
    {
        if (string.IsNullOrEmpty(id) || !cache.TryGetValue($"session:{id}", out AuthResponseDto? user))
        {
            return null;
        }

        return user is not null && user.Expiration.ToUniversalTime() > DateTime.UtcNow ? user : null;
    }

    public void RemoveSession(string? id)
    {
        if (!string.IsNullOrEmpty(id))
        {
            cache.Remove($"session:{id}");
        }
    }

    internal static ClaimsPrincipal CreatePrincipal(string id, AuthResponseDto user)
    {
        var claims = new List<Claim>
        {
            new(SessionIdClaim, id),
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(ClaimTypes.Email, user.Email)
        };
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (user.ClubId is int clubId)
        {
            claims.Add(new Claim("ClubId", clubId.ToString(CultureInfo.InvariantCulture)));
        }

        if (user.PlayerId is int playerId)
        {
            claims.Add(new Claim("PlayerId", playerId.ToString(CultureInfo.InvariantCulture)));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
