using System.Net;
using System.Net.Http.Headers;

namespace SplitBillApp.Services;

public sealed class AuthenticatedHttpHandler(IAuthSessionService authSession) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await authSession.GetValidAccessTokenAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var refreshed = await authSession.RefreshTokenAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(refreshed) && !string.Equals(refreshed, token, StringComparison.Ordinal))
            {
                response.Dispose();
                using var retry = await CloneRequestAsync(request, cancellationToken);
                retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed);
                return await base.SendAsync(retry, cancellationToken);
            }
        }

        return response;
    }

    private static async Task<HttpRequestMessage> CloneRequestAsync(
        HttpRequestMessage original,
        CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri)
        {
            Version = original.Version
        };

        foreach (var header in original.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (original.Content is not null)
        {
            var bytes = await original.Content.ReadAsByteArrayAsync(cancellationToken);
            var contentCopy = new ByteArrayContent(bytes);
            foreach (var header in original.Content.Headers)
            {
                contentCopy.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            clone.Content = contentCopy;
        }

        return clone;
    }
}
