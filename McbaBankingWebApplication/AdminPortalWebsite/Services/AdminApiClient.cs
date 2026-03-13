using System.Net.Http.Headers;
using System.Text.Json;

//AdminApiClient
public class AdminApiClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _cfg;
    public AdminApiClient(HttpClient http, IConfiguration cfg)
    { _http = http; _cfg = cfg; }

    private async Task VerifyAuthenticationAsync()
    {
        // Get the JWT token
        if (_http.DefaultRequestHeaders.Authorization is null)
        {
            var res = await _http.PostAsJsonAsync("api/auth/login", new { username = "admin", password = "admin" });
            res.EnsureSuccessStatusCode();
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            var token = json.GetProperty("token").GetString();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        
    }

    //Get the list of Payee details
    public async Task<List<PayeeDto>> GetPayeesAsync(string? postcode = null)
    {
        await VerifyAuthenticationAsync();
        var url = string.IsNullOrWhiteSpace(postcode) ? "api/payees" : $"api/payees?postcode={postcode}";
        return await _http.GetFromJsonAsync<List<PayeeDto>>(url) ?? [];
    }

    //Update the Payee details
    public async Task UpdatePayeeAsync(int id, PayeeDto dto)
    {
        await VerifyAuthenticationAsync();
        (await _http.PutAsJsonAsync($"api/payees/{id}", dto)).EnsureSuccessStatusCode();
    }

    //Get the Bill Pay details
    public async Task<List<BillPayDto>> GetBillPaysAsync(int? customerId = null)
    {
        await VerifyAuthenticationAsync();
        var url = customerId is null ? "api/billpays" : $"api/billpays?customerId={customerId}";
        return await _http.GetFromJsonAsync<List<BillPayDto>>(url) ?? [];
    }

    public async Task BlockBillAsync(int id) { await VerifyAuthenticationAsync(); (await _http.PostAsync($"api/billpays/{id}/block", null)).EnsureSuccessStatusCode(); }
    public async Task UnblockBillAsync(int id) { await VerifyAuthenticationAsync(); (await _http.PostAsync($"api/billpays/{id}/unblock", null)).EnsureSuccessStatusCode(); }
}

public record PayeeDto(int PayeeID, string Name, string Address, string City, string State, string Postcode, string Phone);
public record BillPayDto(int BillPayID, int AccountNumber, int PayeeID, decimal Amount, DateTime ScheduleTimeUtc, string Period, string Status);

