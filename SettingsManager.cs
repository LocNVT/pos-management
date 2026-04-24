using System.Text.Json;
using System.Text.Json.Serialization;

namespace POSGoogleSheets;

public class AppSettings
{
    [JsonPropertyName("credentialFile")]
    public string CredentialFile { get; set; } = "service-account.json";

    [JsonPropertyName("spreadsheetId")]
    public string SpreadsheetId { get; set; } = "";

    [JsonPropertyName("sheetName")]
    public string SheetName { get; set; } = "";

    [JsonPropertyName("storeName")]
    public string StoreName { get; set; } = "My Store";

    [JsonPropertyName("ordersSheetName")]
    public string OrdersSheetName { get; set; } = "Orders";

    [JsonPropertyName("orderDetailsSheetName")]
    public string OrderDetailsSheetName { get; set; } = "OrderDetails";

    [JsonPropertyName("apiUrl")]
    public string ApiUrl { get; set; } = "";

    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = "";
}

public static class SettingsManager
{
    private static readonly string FilePath = Path.Combine(
        AppContext.BaseDirectory, "config.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
            }
        }
        catch { /* fallback to defaults */ }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(FilePath, json);
        }
        catch { /* ignore save failures silently */ }
    }
}
