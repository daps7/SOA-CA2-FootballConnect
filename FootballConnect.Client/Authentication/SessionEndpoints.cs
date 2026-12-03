using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using FootballConnect.Client.DTOs;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace FootballConnect.Client.Authentication;

public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this WebApplication app)
    {
        var session = app.MapGroup("/session");
        session.MapGet("/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken });
        }).AllowAnonymous();

        session.MapPost("/login", LoginAsync).AllowAnonymous();
        session.MapPost("/logout", LogoutAsync).RequireAuthorization();
    }

    private static async Task<IResult> LoginAsync(
        LoginDto dto, HttpContext context, IHttpClientFactory factory, UserSessionStore sessions,
        IAntiforgery antiforgery)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
        {
            return Results.BadRequest(new { message = "Invalid security token. Please try again." });
        }

        if (!Validator.TryValidateObject(dto, new ValidationContext(dto), null, validateAllProperties: true))
        {
            return Results.BadRequest(new { message = "Enter a valid email address and password." });
        }

        try
        {
            using var client = factory.CreateClient("FootballConnectApi");
            using var response = await client.PostAsJsonAsync("api/auth/login", dto, context.RequestAborted);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Results.Json(new { message = "Invalid email or password, or account unavailable." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            if (!response.IsSuccessStatusCode)
            {
                return Results.Json(new { message = "Unable to sign in. Please try again." },
                    statusCode: StatusCodes.Status502BadGateway);
            }

            var user = await response.Content.ReadFromJsonAsync<AuthResponseDto>(context.RequestAborted);
            if (user is null || string.IsNullOrWhiteSpace(user.UserId) || string.IsNullOrWhiteSpace(user.Token) ||
                user.Email is null || user.Roles is null || user.Expiration.ToUniversalTime() <= DateTime.UtcNow)
            {
                return UnexpectedResponse();
            }

            var previousId = context.User.FindFirstValue(UserSessionStore.SessionIdClaim);
            var id = sessions.CreateSession(user);
            try
            {
                var identity = new ClaimsIdentity([new Claim(UserSessionStore.SessionIdClaim, id)],
                    CookieAuthenticationDefaults.AuthenticationScheme);
                await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity), new AuthenticationProperties
                    {
                        IsPersistent = true,
                        AllowRefresh = false,
                        ExpiresUtc = new DateTimeOffset(user.Expiration.ToUniversalTime())
                    });
            }
            catch
            {
                sessions.RemoveSession(id);
                throw;
            }

            sessions.RemoveSession(previousId);
            return Results.Ok(new { message = "Login successful." });
        }
        catch (HttpRequestException)
        {
            return Results.Json(new { message = "Unable to connect to the FootballConnect API." },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            return Results.Json(new { message = "The request timed out. Please try again." },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (JsonException)
        {
            return UnexpectedResponse();
        }
        catch (NotSupportedException)
        {
            return UnexpectedResponse();
        }
    }

    private static async Task<IResult> LogoutAsync(
        HttpContext context, UserSessionStore sessions, IAntiforgery antiforgery)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
        {
            return Results.BadRequest(new { message = "Invalid security token. Please try again." });
        }

        sessions.RemoveSession(context.User.FindFirstValue(UserSessionStore.SessionIdClaim));
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Ok(new { message = "Logged out successfully." });
    }

    private static async Task<bool> HasValidAntiforgeryTokenAsync(HttpContext context, IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static IResult UnexpectedResponse() =>
        Results.Json(new { message = "Unexpected API response." }, statusCode: StatusCodes.Status502BadGateway);
}
