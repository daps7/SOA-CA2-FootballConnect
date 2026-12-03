using System.Security.Claims;
using FootballConnect.Client.DTOs;
using Microsoft.AspNetCore.Components.Authorization;

namespace FootballConnect.Client.Authentication;

public sealed class CustomAuthenticationStateProvider(UserSessionStore sessions) :
    AuthenticationStateProvider, IHostEnvironmentAuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private Task<AuthenticationState> _initialState = Task.FromResult(Anonymous);
    private string? _sessionId;
    private CancellationTokenSource? _monitor;
    private int _stateVersion;

    public AuthResponseDto? CurrentUser => sessions.GetSession(_sessionId);
    public string? Token => CurrentUser?.Token;

    public void SetAuthenticationState(Task<AuthenticationState> authenticationStateTask)
    {
        StopMonitor();
        _sessionId = null;
        _initialState = RestoreSessionAsync(authenticationStateTask, ++_stateVersion);
        NotifyAuthenticationStateChanged(_initialState);
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var state = await _initialState;
        return CurrentUser is null ? Anonymous : state;
    }

    public void MarkUserAsLoggedOut()
    {
        sessions.RemoveSession(_sessionId);
        ClearAuthenticationState();
    }

    internal void InvalidateSession(AuthResponseDto user)
    {
        if (ReferenceEquals(CurrentUser, user))
        {
            MarkUserAsLoggedOut();
        }
    }

    private async Task<AuthenticationState> RestoreSessionAsync(Task<AuthenticationState> hostState, int version)
    {
        var state = await hostState;
        var sessionId = state.User.FindFirstValue(UserSessionStore.SessionIdClaim);
        if (version != _stateVersion || state.User.Identity?.IsAuthenticated != true ||
            sessionId is null || sessions.GetSession(sessionId) is null)
        {
            return Anonymous;
        }

        _sessionId = sessionId;
        _monitor = new CancellationTokenSource();
        _ = MonitorSessionAsync(sessionId, _monitor.Token);
        return state;
    }

    private async Task MonitorSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (sessions.GetSession(sessionId) is null && _sessionId == sessionId &&
                    !cancellationToken.IsCancellationRequested)
                {
                    ClearAuthenticationState();
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The circuit closed or its session changed.
        }
    }

    private void ClearAuthenticationState()
    {
        ++_stateVersion;
        StopMonitor();
        _sessionId = null;
        _initialState = Task.FromResult(Anonymous);
        NotifyAuthenticationStateChanged(_initialState);
    }

    private void StopMonitor()
    {
        _monitor?.Cancel();
        _monitor?.Dispose();
        _monitor = null;
    }

    public void Dispose()
    {
        ++_stateVersion;
        StopMonitor();
        _sessionId = null;
    }
}
