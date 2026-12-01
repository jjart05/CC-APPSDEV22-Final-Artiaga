using System.Net.Http.Headers;

namespace SentimentDashboardUI.Services;

public class AuthorizedHttpHandler : DelegatingHandler
{
    private readonly AuthSession _session;

    public AuthorizedHttpHandler(AuthSession session)
    {
        _session = session;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_session.Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
