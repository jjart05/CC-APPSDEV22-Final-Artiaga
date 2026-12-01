using System.Net.Http.Json;
using Microsoft.JSInterop;
using SentimentDashboardUI.Models;

namespace SentimentDashboardUI.Services;

public class AuthService
{
    private const string TokenKey = "sf_token";
    private const string UserKey = "sf_user";
    private const string RoleKey = "sf_role";

    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly AuthSession _session;

    public AuthService(HttpClient http, IJSRuntime js, AuthSession session)
    {
        _http = http;
        _js = js;
        _session = session;
    }

    public string? Token
    {
        get => _session.Token;
        private set => _session.Token = value;
    }

    public string? Username
    {
        get => _session.Username;
        private set => _session.Username = value;
    }

    public string? Role
    {
        get => _session.Role;
        private set => _session.Role = value;
    }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);

    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);

    public event Action? AuthStateChanged;

    public async Task InitializeAsync()
    {
        Token = await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
        Username = await _js.InvokeAsync<string?>("localStorage.getItem", UserKey);
        Role = await _js.InvokeAsync<string?>("localStorage.getItem", RoleKey);
        AuthStateChanged?.Invoke();
    }

    public async Task<bool> LoginAsync(LoginRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", request);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (payload is null || string.IsNullOrWhiteSpace(payload.Token))
        {
            return false;
        }

        Token = payload.Token;
        Username = payload.Username;
        Role = payload.Role;

        await _js.InvokeVoidAsync("localStorage.setItem", TokenKey, Token);
        await _js.InvokeVoidAsync("localStorage.setItem", UserKey, Username);
        await _js.InvokeVoidAsync("localStorage.setItem", RoleKey, Role);
        AuthStateChanged?.Invoke();
        return true;
    }

    public async Task LogoutAsync()
    {
        Token = null;
        Username = null;
        Role = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", UserKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", RoleKey);
        AuthStateChanged?.Invoke();
    }
}
