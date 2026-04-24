using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace POSGoogleSheets;

public class ApiService
{
    private readonly HttpClient _http;
    private readonly string _apiUrl;
    private readonly string _apiKey;

    public ApiService(string apiUrl, string apiKey)
    {
        _apiUrl = apiUrl;
        _apiKey = apiKey;
        _http = new HttpClient();
        
        // Add a long timeout for Google Sheets operations
        _http.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        var request = new { action = "getProducts", apiKey = _apiKey };
        var response = await PostAsync<ApiResponse<List<Product>>>(request);
        return response?.Data ?? new List<Product>();
    }

    public async Task<(bool Success, string Message)> CreateSaleAsync(Order order)
    {
        var payload = new
        {
            orderCode = order.OrderCode,
            total = (double)order.GrandTotal,
            items = order.Details.Select(d => new
            {
                code = d.ProductCode,
                qty = d.Quantity,
                price = (double)d.Price
            }).ToList()
        };

        var request = new { action = "createSale", apiKey = _apiKey, payload = payload };
        var response = await PostAsync<ApiResponse<object>>(request);
        return (response?.Success ?? false, response?.Error ?? "Unknown error");
    }

    public async Task<(bool Success, string Message)> CreatePurchaseAsync(PurchaseOrder po)
    {
        var payload = new
        {
            poCode = po.POCode,
            vendor = po.Vendor,
            total = (double)po.Total,
            items = po.Items.Select(i => new
            {
                code = i.ProductCode,
                name = i.ProductName,
                qty = i.Qty,
                cost = (double)i.Cost
            }).ToList()
        };

        var request = new { action = "createPurchase", apiKey = _apiKey, payload = payload };
        var response = await PostAsync<ApiResponse<object>>(request);
        return (response?.Success ?? false, response?.Error ?? "Unknown error");
    }

    public async Task<List<LoadedOrderRow>> GetRecentHistoryAsync(string type)
    {
        var request = new { action = "getRecentHistory", apiKey = _apiKey, payload = new { type = type } };
        var response = await PostAsync<ApiResponse<List<LoadedOrderRow>>>(request);
        return response?.Data ?? new List<LoadedOrderRow>();
    }

    private async Task<T?> PostAsync<T>(object body)
    {
        try
        {
            // We use simple retries (3 times)
            int retries = 3;
            while (retries > 0)
            {
                try
                {
                    var response = await _http.PostAsJsonAsync(_apiUrl, body);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadFromJsonAsync<T>();
                }
                catch (HttpRequestException) when (retries > 1)
                {
                    retries--;
                    await Task.Delay(1000); // Wait 1s between retries
                }
                catch (Exception)
                {
                    throw;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"API Error: {ex.Message}");
        }
        return default;
    }

    private class ApiResponse<T>
    {
        [JsonPropertyName("success")] public bool Success { get; set; }
        [JsonPropertyName("data")]    public T?   Data    { get; set; }
        [JsonPropertyName("error")]   public string? Error { get; set; }
    }
}
