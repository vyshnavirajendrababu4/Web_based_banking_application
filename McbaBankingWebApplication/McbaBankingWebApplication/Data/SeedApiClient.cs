using System.Text.Json;

//SeedApiClient
public class SeedApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SeedApiClient(HttpClient http) => _http = http;

    public async Task<List<CustomerDto>> GetCustomersAsync()
    {
        // Endpoint to expose the customers/
        using var resp = await _http.GetAsync("customers/");
        resp.EnsureSuccessStatusCode();

        await using var s = await resp.Content.ReadAsStreamAsync();
        var data = await JsonSerializer.DeserializeAsync<List<CustomerDto>>(s, JsonOpts);
        return data ?? new List<CustomerDto>();
    }
}
