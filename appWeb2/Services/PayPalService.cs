using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace appWeb2.Services
{
    public class PayPalService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        private string ClientId     => _config["PayPal:ClientId"]!;
        private string ClientSecret => _config["PayPal:ClientSecret"]!;
        private string BaseUrl      => _config["PayPal:BaseUrl"]!;

        public PayPalService(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        // ------------------------------------------------------------------ //
        //  1. Obtener Access Token (OAuth 2.0 client_credentials)             //
        // ------------------------------------------------------------------ //
        public async Task<string> GetAccessTokenAsync()
        {
            var client = _httpClientFactory.CreateClient();

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}")
            );

            var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/oauth2/token");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            request.Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "client_credentials")
            });

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            return doc.RootElement.GetProperty("access_token").GetString()!;
        }

        // ------------------------------------------------------------------ //
        //  2. Crear orden en PayPal y devolver la URL de aprobación           //
        // ------------------------------------------------------------------ //
        public async Task<string> CreateOrderAsync(decimal amount, string returnUrl, string cancelUrl)
        {
            var token  = await GetAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();

            var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v2/checkout/orders");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var body = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        amount = new
                        {
                            currency_code = "USD",
                            value = amount.ToString("F2", CultureInfo.InvariantCulture)
                        }
                    }
                },
                application_context = new
                {
                    return_url = returnUrl,
                    cancel_url = cancelUrl
                }
            };

            request.Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json"
            );

            var response     = await client.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(responseBody);

            foreach (var link in doc.RootElement.GetProperty("links").EnumerateArray())
            {
                if (link.GetProperty("rel").GetString() == "approve")
                    return link.GetProperty("href").GetString()!;
            }

            throw new Exception("PayPal no devolvió una URL de aprobación.");
        }

        // ------------------------------------------------------------------ //
        //  3. Capturar el pago y devolver (estado, idTransaccion)             //
        // ------------------------------------------------------------------ //
        public async Task<(string Status, string TransactionId)> CaptureOrderAsync(string orderId)
        {
            var token  = await GetAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/v2/checkout/orders/{orderId}/capture"
            );
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");

            var response     = await client.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(responseBody);

            var status = doc.RootElement
                .GetProperty("status")
                .GetString()!;

            var transactionId = doc.RootElement
                .GetProperty("purchase_units")[0]
                .GetProperty("payments")
                .GetProperty("captures")[0]
                .GetProperty("id")
                .GetString()!;

            return (status, transactionId);
        }
    }
}
