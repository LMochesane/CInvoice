using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace CInvoice.Client.Auth;

public sealed class ApiAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly HttpClient _http;
    private readonly ILogger<ApiAuthenticationStateProvider> _logger;
    private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());

    public ApiAuthenticationStateProvider(
        HttpClient http,
        ILogger<ApiAuthenticationStateProvider> logger)
    {
        _http = http;
        _logger = logger;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            using var response = await _http.GetAsync("api/auth/me");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new AuthenticationState(Anonymous);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "The current-user endpoint returned HTTP {StatusCode}. Treating the user as anonymous.",
                    (int)response.StatusCode);
                return new AuthenticationState(Anonymous);
            }

            var user = await response.Content.ReadFromJsonAsync<CurrentUserDto>();
            if (user is null || string.IsNullOrWhiteSpace(user.Email))
            {
                return new AuthenticationState(Anonymous);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.Email),
                new(ClaimTypes.Email, user.Email)
            };

            if (!string.IsNullOrWhiteSpace(user.UserName))
            {
                claims.Add(new Claim("username", user.UserName));
            }

            var identity = new ClaimsIdentity(claims, authenticationType: "Cookie");
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Unable to contact the current-user endpoint. Treating the user as anonymous.");
            return new AuthenticationState(Anonymous);
        }
        catch (System.Text.Json.JsonException exception)
        {
            _logger.LogWarning(exception, "The current-user endpoint returned invalid JSON. Treating the user as anonymous.");
            return new AuthenticationState(Anonymous);
        }
        catch (OperationCanceledException exception)
        {
            _logger.LogWarning(exception, "The current-user request was canceled or timed out. Treating the user as anonymous.");
            return new AuthenticationState(Anonymous);
        }
    }

    public void NotifyAuthenticationStateChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private sealed class CurrentUserDto
    {
        public string? UserName { get; set; }
        public string? Email { get; set; }
    }
}