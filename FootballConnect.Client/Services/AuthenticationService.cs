using System.Net;
using FootballConnect.Client.DTOs;
using Microsoft.JSInterop;

namespace FootballConnect.Client.Services;

public class AuthenticationService(IHttpClientFactory factory, IJSRuntime jsRuntime)
{
    public async Task<(bool Success, string Message)> LoginAsync(LoginDto dto)
    {
        try
        {
            var result = await jsRuntime.InvokeAsync<SessionLoginResult>("footballSession.login", dto);
            return (result.Success, result.Message);
        }
        catch (JSException)
        {
            return (false, "Unable to establish a login session. Please try again.");
        }
        catch (OperationCanceledException)
        {
            return (false, "The sign-in request timed out. Please try again.");
        }
    }

    public async Task<(bool Success, string Message)> RegisterAsync(RegisterDto dto)
    {
        try
        {
            using var client = factory.CreateClient("FootballConnectApi");
            using var response = await client.PostAsJsonAsync("api/auth/register", dto);
            return response.StatusCode switch
            {
                HttpStatusCode.Created => (true, "Account created successfully."),
                HttpStatusCode.BadRequest => (false, "Registration failed. Check your details and password requirements."),
                _ => (false, "Unable to register your account.")
            };
        }
        catch (HttpRequestException)
        {
            return (false, "Unable to connect to the FootballConnect API.");
        }
        catch (OperationCanceledException)
        {
            return (false, "The request timed out. Please try again.");
        }
    }

    public async Task<bool> LogoutAsync()
    {
        try
        {
            return await jsRuntime.InvokeAsync<bool>("footballSession.logout");
        }
        catch (JSException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public class SessionLoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
