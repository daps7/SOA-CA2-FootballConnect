using System.Net;
using System.Net.Http.Headers;
using FootballConnect.Client.Authentication;

namespace FootballConnect.Client.Services;

public class ApiService(IHttpClientFactory clientFactory, CustomAuthenticationStateProvider state)
{
    public async Task<T?> GetAsync<T>(string endpoint)
    {
        using var response = await SendAsync(HttpMethod.Get, endpoint);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    public Task<HttpResponseMessage> PostAsync<T>(string endpoint, T data) =>
        SendAsync(HttpMethod.Post, endpoint, JsonContent.Create(data));

    public Task<HttpResponseMessage> PutAsync<T>(string endpoint, T data) =>
        SendAsync(HttpMethod.Put, endpoint, JsonContent.Create(data));

    public Task<HttpResponseMessage> DeleteAsync(string endpoint) =>
        SendAsync(HttpMethod.Delete, endpoint);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string endpoint, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, endpoint) { Content = content };
        var user = state.CurrentUser;
        if (user is null || string.IsNullOrWhiteSpace(user.Token))
        {
            state.MarkUserAsLoggedOut();
            throw new UnauthorizedAccessException("You must sign in first.");
        }

        using var client = clientFactory.CreateClient("FootballConnectApi");
        var baseAddress = client.BaseAddress!;
        var target = new Uri(baseAddress, endpoint);
        if (target.GetLeftPart(UriPartial.Authority) != baseAddress.GetLeftPart(UriPartial.Authority))
        {
            throw new ArgumentException("The endpoint must use the configured FootballConnect API origin.", nameof(endpoint));
        }

        request.RequestUri = target;
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);
        var response = await client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            state.InvalidateSession(user);
        }

        return response;
    }
}
