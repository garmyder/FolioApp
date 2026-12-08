// Folio.Plugins.Opds/Client/OpdsClient.cs

using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Xml;
using Folio.Plugins.Opds.Feed;

namespace Folio.Plugins.Opds.Client;

/// <summary>
/// HTTP access to one OPDS catalog: pages, covers and book downloads.
/// HTTP Basic credentials are sent only to the catalog's own host, including after redirects.
/// </summary>
public sealed class OpdsClient {
    private const int MaxRedirects = 5;
    private const string FeedAccept = "application/atom+xml, application/xml;q=0.9, */*;q=0.5";

    // Shared by all catalogs. Redirects are followed manually (see SendAsync):
    // the built-in handler drops the Authorization header on every redirect.
    private static readonly HttpClient Http = CreateHttpClient();

    private readonly AuthenticationHeaderValue? _authorization;

    public OpdsClient(OpdsServer server)
        : this(ParseRoot(server.Url), server.Username, CredentialProtector.Unprotect(server.ProtectedPassword)) { }

    internal OpdsClient(Uri rootUri, string username, string password) {
        RootUri = rootUri;

        if (username.Length > 0) {
            _authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));
        }
    }

    /// <summary>The catalog's start address, as set in the settings.</summary>
    public Uri RootUri { get; }

    /// <summary>Loads and parses a catalog page.</summary>
    public async Task<OpdsFeed> GetFeedAsync(Uri url, CancellationToken ct = default) {
        using var response = await SendAsync(url, FeedAccept, ct);
        var bytes = await ReadBytesAsync(response, ct);

        try {
            // The final address (after redirects) is the base for the page's relative links.
            return OpdsFeedParser.Parse(new MemoryStream(bytes), response.RequestMessage?.RequestUri ?? url);
        } catch (Exception ex) when (ex is XmlException or FormatException) {
            throw new OpdsException("The catalog returned a page that is not a valid OPDS feed.", ex);
        }
    }

    /// <summary>Downloads a small resource such as a cover image.</summary>
    public async Task<byte[]> GetBytesAsync(Uri url, CancellationToken ct = default) {
        using var response = await SendAsync(url, "image/*, */*;q=0.5", ct);
        return await ReadBytesAsync(response, ct);
    }

    /// <summary>
    /// Starts a download and returns the response as soon as its headers arrive (the body is not read yet),
    /// so the caller can inspect Content-Disposition and stream the file. The caller disposes the response.
    /// </summary>
    public Task<HttpResponseMessage> GetAsync(Uri url, CancellationToken ct = default) =>
        SendAsync(url, accept: null, ct);

    // Sends a GET and follows redirects by hand. Returns a successful response; any failure becomes an OpdsException.
    private async Task<HttpResponseMessage> SendAsync(Uri url, string? accept, CancellationToken ct) {
        try {
            for (var hop = 0; hop <= MaxRedirects; hop++) {
                // Links come from the catalog's own pages, so they may point anywhere (mailto:, ftp:, ...).
                if (url.Scheme is not ("http" or "https"))
                    throw new OpdsException($"The catalog points to an unsupported address: {url}");

                // A body-less GET request holds nothing to dispose, and the response keeps a reference to it.
                var request = new HttpRequestMessage(HttpMethod.Get, url);
                if (accept is not null)
                    request.Headers.Accept.ParseAdd(accept);
                if (_authorization is not null && SameHost(url, RootUri))
                    request.Headers.Authorization = _authorization;

                var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

                if (IsRedirect(response.StatusCode) && response.Headers.Location is { } location) {
                    response.Dispose();
                    url = new Uri(url, location);
                    continue;
                }

                if (response.IsSuccessStatusCode)
                    return response;

                var error = ToException(response);
                response.Dispose();
                throw error;
            }

            throw new OpdsException("The catalog redirected too many times.");
        } catch (HttpRequestException ex) {
            throw new OpdsException($"Cannot reach the catalog: {ex.Message}", ex);
        } catch (OperationCanceledException) when (!ct.IsCancellationRequested) {
            throw new OpdsException("The catalog did not respond in time.");
        }
    }

    private static async Task<byte[]> ReadBytesAsync(HttpResponseMessage response, CancellationToken ct) {
        try {
            return await response.Content.ReadAsByteArrayAsync(ct);
        } catch (Exception ex) when (ex is HttpRequestException or IOException) {
            throw new OpdsException($"The connection to the catalog was interrupted: {ex.Message}", ex);
        }
    }

    private OpdsException ToException(HttpResponseMessage response) => response.StatusCode switch {
        HttpStatusCode.Unauthorized => new(_authorization is null
            ? "The catalog requires a login: set it in the OPDS settings."
            : "The catalog rejected the login or password."),
        HttpStatusCode.Forbidden => new("Access to this page is forbidden."),
        HttpStatusCode.NotFound => new("The page was not found in the catalog."),
        HttpStatusCode.TooManyRequests => new("The catalog is limiting requests; try again in a moment."),
        _ => new($"The catalog returned an error: {(int)response.StatusCode} {response.ReasonPhrase}.")
    };

    private static bool IsRedirect(HttpStatusCode status) =>
        status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

    private static bool SameHost(Uri a, Uri b) => string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase);

    private static Uri ParseRoot(string url) =>
        OpdsServer.IsValidUrl(url)
            ? new Uri(url)
            : throw new OpdsException($"'{url}' is not a valid catalog address.");

    private static HttpClient CreateHttpClient() {
        var client = new HttpClient(new SocketsHttpHandler {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        }) { Timeout = TimeSpan.FromSeconds(60) };

        client.DefaultRequestHeaders.UserAgent.ParseAdd("Folio-OPDS/1.0");
        return client;
    }
}
