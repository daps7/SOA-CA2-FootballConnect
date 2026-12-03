using System.Net;
using System.Text.Json;
using FootballConnect.Client.Authentication;
using FootballConnect.Client.DTOs;

namespace FootballConnect.Client.Services;

public class AuthenticationService(
    IHttpClientFactory clientFactory, CustomAuthenticationStateProvider state)
{
    public Task<(bool Success, string Message)> LoginAsync(LoginDto dto)
    {
        return SubmitAsync("api/auth/login", dto, async response =>
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return (false, "Invalid email or password, or account unavailable.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return (false, "Unable to sign in. Please try again.");
            }

            var user = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
            if (user is null || string.IsNullOrWhiteSpace(user.UserId) ||
                string.IsNullOrWhiteSpace(user.Token) || user.Roles is null ||
                user.Expiration.ToUniversalTime() <= DateTime.UtcNow)
            {
                return (false, "Invalid authentication response.");
            }

            state.MarkUserAsAuthenticated(user);
            return (true, "Login successful.");
        });
    }

    public Task<(bool Success, string Message)> RegisterAsync(RegisterDto dto)
    {
        return SubmitAsync("api/auth/register", dto, response => Task.FromResult(response.StatusCode switch
        {
            HttpStatusCode.Created => (true, "Account created successfully."),
            HttpStatusCode.BadRequest => (false, "Registration failed. Check your details and password requirements."),
            _ => (false, "Unable to register your account.")
        }));
    }

    public void Logout() => state.MarkUserAsLoggedOut();

    private async Task<(bool Success, string Message)> SubmitAsync<T>(
        string endpoint, T dto, Func<HttpResponseMessage, Task<(bool Success, string Message)>> handleResponse)
    {
        try
        {
            using var client = clientFactory.CreateClient("FootballConnectApi");
            using var response = await client.PostAsJsonAsync(endpoint, dto);
            return await handleResponse(response);
        }
        catch (HttpRequestException)
        {
            return (false, "Unable to connect to the FootballConnect API.");
        }
        catch (TaskCanceledException)
        {
            return (false, "The request timed out. Please try again.");
        }
        catch (JsonException)
        {
            return (false, "Invalid authentication response.");
        }
        catch (NotSupportedException)
        {
            return (false, "Invalid authentication response.");
        }
    }
}
