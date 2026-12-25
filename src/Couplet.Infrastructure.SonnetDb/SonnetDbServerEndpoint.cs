using System.Net.Http.Headers;

namespace Couplet.Infrastructure.SonnetDb;

/// <summary>
/// Couplet 连接独立 SonnetDB Server 所需的远程端点。
/// </summary>
internal sealed record SonnetDbServerEndpoint(
    Uri BaseUri,
    string DatabaseName,
    string? Token)
{
    /// <summary>
    /// 解析仅允许远程协议的 SonnetDB 连接串。
    /// </summary>
    public static SonnetDbServerEndpoint Parse(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string part in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = part.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0)
            {
                values[part[..separator].Trim()] = part[(separator + 1)..].Trim();
            }
        }

        if (!values.TryGetValue("Data Source", out string? dataSource)
            || !Uri.TryCreate(dataSource, UriKind.Absolute, out Uri? sourceUri)
            || (!string.Equals(sourceUri.Scheme, "sonnetdb+http", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(sourceUri.Scheme, "sonnetdb+https", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "Couplet requires an independent SonnetDB Server connection using sonnetdb+http:// or sonnetdb+https://.");
        }

        string scheme = sourceUri.Scheme.EndsWith("https", StringComparison.OrdinalIgnoreCase)
            ? Uri.UriSchemeHttps
            : Uri.UriSchemeHttp;
        Uri baseUri = new UriBuilder(sourceUri)
        {
            Scheme = scheme,
            Path = "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
        string databaseName = values.TryGetValue("Database", out string? configuredDatabase)
            && !string.IsNullOrWhiteSpace(configuredDatabase)
            ? configuredDatabase
            : sourceUri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()
                ?? throw new InvalidOperationException("The SonnetDB Server database name is missing.");

        return new SonnetDbServerEndpoint(
            baseUri,
            Uri.UnescapeDataString(databaseName),
            values.TryGetValue("Token", out string? token) && !string.IsNullOrWhiteSpace(token)
                ? token
                : null);
    }

    /// <summary>
    /// 探测 SonnetDB Server readiness，不返回令牌或数据库内容。
    /// </summary>
    public async Task<SonnetDbServerProbeResult> ProbeAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(BaseUri, "health/ready"));
        if (!string.IsNullOrWhiteSpace(Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        using HttpResponseMessage response = await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        return new SonnetDbServerProbeResult(
            response.IsSuccessStatusCode,
            (int)response.StatusCode,
            DatabaseName);
    }
}

/// <summary>SonnetDB Server readiness 探针结果。</summary>
internal sealed record SonnetDbServerProbeResult(
    bool Ready,
    int StatusCode,
    string DatabaseName);
