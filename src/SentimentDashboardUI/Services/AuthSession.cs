namespace SentimentDashboardUI.Services;

/// <summary>
/// Holds the signed-in user. Kept separate from <see cref="AuthService"/>
/// so the HTTP handler can read the token without creating a dependency loop.
/// </summary>
public class AuthSession
{
    public string? Token { get; set; }

    public string? Username { get; set; }

    public string? Role { get; set; }
}
