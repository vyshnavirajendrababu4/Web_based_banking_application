using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

//ApiAuthenticationHandler
public class ApiAuthenticationHandler : DelegatingHandler
{
    private readonly IConfiguration _cfg;
    private string? _cachedToken;

    public ApiAuthenticationHandler(IConfiguration cfg) => _cfg = cfg;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        //Getch the token if the cached token is empty
        if (string.IsNullOrEmpty(_cachedToken))
            _cachedToken = await FetchTokenAsync(ct);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _cachedToken);

        var response = await base.SendAsync(request, ct);

        //Check if the status code is Unauthorized
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            _cachedToken = await FetchTokenAsync(ct);
            response.Dispose();

            var clone = await CloneAsync(request, ct);
            clone.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _cachedToken);
            return await base.SendAsync(clone, ct);
        }

        return response;
    }

    //Method to fetch the token
    private async Task<string> FetchTokenAsync(CancellationToken ct)
    {
        var baseUrl = _cfg["AdminApi:BaseUrl"]!;
        using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

        var payload = new { username = _cfg["AdminApi:Username"], password = _cfg["AdminApi:Password"] };
        using var res = await http.PostAsync("api/auth/login",
            new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"), ct);

        res.EnsureSuccessStatusCode();

        using var stream = await res.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var token = doc.RootElement.GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Admin API did not return a token.");

        return token!;
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        // Copy the headers
        foreach (var h in request.Headers) clone.Headers.TryAddWithoutValidation(h.Key, h.Value);

        // Copy the request content if available
        if (request.Content != null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync(ct);
            clone.Content = new ByteArrayContent(bytes);
            foreach (var h in request.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(h.Key, h.Value);
        }

        return clone;
    }
}
