using System.Globalization;
using System.Security.Claims;
using FootballConnect.Client.DTOs;
using Microsoft.AspNetCore.Components.Authorization;

namespace FootballConnect.Client.Authentication;

public sealed class CustomAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private AuthResponseDto? _currentUser;
    private CancellationTokenSource? _expirationCancellation;

    public AuthResponseDto? CurrentUser =>
        _currentUser is { } user && user.Expiration.ToUniversalTime() > DateTime.UtcNow ? user : null;

    public string? Token => CurrentUser?.Token;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (CurrentUser is not { } user)
        {
            return Task.FromResult(Anonymous);
        }

        var claims = new List<Claim>
        {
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

        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "FootballConnect"))));
    }

    public void MarkUserAsAuthenticated(AuthResponseDto user)
    {
        CancelExpirationTimer();
        _currentUser = user;
        _expirationCancellation = new CancellationTokenSource();
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        _ = MonitorExpirationAsync(user, _expirationCancellation.Token);
    }

    public void MarkUserAsLoggedOut()
    {
        CancelExpirationTimer();
        if (_currentUser is null)
        {
            return;
        }

        _currentUser = null;
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }

    internal void InvalidateSession(AuthResponseDto user)
    {
        if (ReferenceEquals(_currentUser, user))
        {
            MarkUserAsLoggedOut();
        }
    }

    private async Task MonitorExpirationAsync(AuthResponseDto user, CancellationToken cancellationToken)
    {
        try
        {
            var remaining = user.Expiration.ToUniversalTime() - DateTime.UtcNow;
            while (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining > TimeSpan.FromDays(1) ? TimeSpan.FromDays(1) : remaining, cancellationToken);
                remaining = user.Expiration.ToUniversalTime() - DateTime.UtcNow;
            }

            if (!cancellationToken.IsCancellationRequested)
            {
                InvalidateSession(user);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The session ended or was replaced.
        }
    }

    private void CancelExpirationTimer()
    {
        _expirationCancellation?.Cancel();
        _expirationCancellation?.Dispose();
        _expirationCancellation = null;
    }

    public void Dispose()
    {
        CancelExpirationTimer();
        _currentUser = null;
    }
}
