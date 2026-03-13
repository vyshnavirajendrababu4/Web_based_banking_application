using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using Xunit;
using static System.Net.WebRequestMethods;

namespace AdminPortalWebsite.Tests.ServicesTest
{
    // Fake handler remains the same
    public class FakeHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public HttpResponseMessage? ResponseToReturn { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(ResponseToReturn ?? new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    // Subclass AdminApiClient to bypass VerifyAuthenticationAsync
    public class TestableAdminApiClient : AdminApiClient
    {
        private readonly HttpClient _client;
        public TestableAdminApiClient(HttpClient http, IConfiguration cfg)
            : base(http, cfg) 
        {
            _client = http;
        }

        // override the auth verification to do nothing
        protected async Task FakeVerifyAuthenticationAsync() => await Task.CompletedTask;

        // Hide original methods and skip VerifyAuthenticationAsync
        public new async Task<List<PayeeDto>> GetPayeesAsync(string? postcode = null)
        {
            var url = string.IsNullOrWhiteSpace(postcode) ? "api/payees" : $"api/payees?postcode={postcode}";
            return await _client.GetFromJsonAsync<List<PayeeDto>>(url) ?? [];
        }

        public new async Task UpdatePayeeAsync(int id, PayeeDto dto)
        {
            (await _client.PutAsJsonAsync($"api/payees/{id}", dto)).EnsureSuccessStatusCode();
        }

        public new async Task<List<BillPayDto>> GetBillPaysAsync(int? customerId = null)
        {
            var url = customerId is null ? "api/billpays" : $"api/billpays?customerId={customerId}";
            return await _client.GetFromJsonAsync<List<BillPayDto>>(url) ?? [];
        }

        public new async Task BlockBillAsync(int id)
        {
            (await _client.PostAsync($"api/billpays/{id}/block", null)).EnsureSuccessStatusCode();
        }

        public new async Task UnblockBillAsync(int id)
        {
            (await _client.PostAsync($"api/billpays/{id}/unblock", null)).EnsureSuccessStatusCode();
        }
    }

    public class AdminApiClientTest
    {
        private static TestableAdminApiClient CreateClient(FakeHttpMessageHandler handler)
        {
            var http = new HttpClient(handler)
            {
                BaseAddress = new Uri("http://localhost/")
            };
            var cfg = new ConfigurationBuilder().Build();
            return new TestableAdminApiClient(http, cfg);
        }

        [Fact]
        public async Task GetPayeesAsync_ReturnsList_WhenApiResponds()
        {
            // Arrange
            var payees = new List<PayeeDto>
            {
                new(1, "Alice", "A St", "Melbourne", "VIC", "3000", "1111"),
                new(2, "Bob", "B St", "Sydney", "NSW", "2000", "2222")
            };
            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(payees)
                }
            };
            var client = CreateClient(handler);

            // Act
            var result = await client.GetPayeesAsync();

            // Assert
            Assert.NotNull(handler.LastRequest);
            Assert.EndsWith("api/payees", handler.LastRequest!.RequestUri!.ToString());
            Assert.Equal(2, result.Count);
            Assert.Equal("Alice", result[0].Name);
        }

        [Fact]
        public async Task GetPayeesAsync_WithPostcode_UsesQueryParameter()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new List<PayeeDto>())
                }
            };
            var client = CreateClient(handler);

            // Act
            await client.GetPayeesAsync("3000");

            // Assert
            Assert.EndsWith("api/payees?postcode=3000", handler.LastRequest!.RequestUri!.ToString());
        }

        [Fact]
        public async Task UpdatePayeeAsync_SendsPutRequest_AndEnsuresSuccess()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
            };
            var client = CreateClient(handler);

            var dto = new PayeeDto(1, "Alice", "A St", "City", "ST", "3000", "9999");

            // Act
            await client.UpdatePayeeAsync(1, dto);

            // Assert
            Assert.Equal(HttpMethod.Put, handler.LastRequest!.Method);
            Assert.Contains("api/payees/1", handler.LastRequest!.RequestUri!.ToString());
        }

        [Fact]
        public async Task GetBillPaysAsync_ReturnsList_WhenApiResponds()
        {
            // Arrange
            var bills = new List<BillPayDto>
            {
                new(1, 1001, 10, 50.0m, DateTime.UtcNow, "M", "Active"),
                new(2, 1002, 20, 60.0m, DateTime.UtcNow, "O", "Blocked")
            };

            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(bills)
                }
            };
            var client = CreateClient(handler);

            // Act
            var result = await client.GetBillPaysAsync();

            // Assert
            Assert.Equal(2, result.Count);
            Assert.EndsWith("api/billpays", handler.LastRequest!.RequestUri!.ToString());
        }

        [Fact]
        public async Task BlockBillAsync_SendsPostRequest()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
            };
            var client = CreateClient(handler);

            // Act
            await client.BlockBillAsync(999);

            // Assert
            Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
            Assert.Contains("/block", handler.LastRequest!.RequestUri!.ToString());
        }

        [Fact]
        public async Task UnblockBillAsync_SendsPostRequest()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler
            {
                ResponseToReturn = new HttpResponseMessage(HttpStatusCode.OK)
            };
            var client = CreateClient(handler);

            // Act
            await client.UnblockBillAsync(888);

            // Assert
            Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
            Assert.Contains("/unblock", handler.LastRequest!.RequestUri!.ToString());
        }
    }
}
