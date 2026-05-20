using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AzureSpeechApp.Services;

public class TranslatorService
{
    private readonly string _translatorKey;
    private readonly string _translatorEndpoint;
    private readonly string _translatorRegion;
    private readonly HttpClient _httpClient;

    public TranslatorService(IConfiguration configuration, HttpClient httpClient)
    {
        _translatorKey = configuration["AzureTranslator:Key"] ?? "";
        _translatorEndpoint = configuration["AzureTranslator:Endpoint"] ?? "https://api.cognitive.microsofttranslator.com";
        _translatorRegion = configuration["AzureTranslator:Region"] ?? "";
        _httpClient = httpClient;
    }

    public async Task<Dictionary<string, string>> TranslateTextAsync(string text, string[] targetLanguages)
    {
        if (string.IsNullOrEmpty(_translatorKey))
            throw new InvalidOperationException("Set AzureTranslator:Key in configuration to enable translation.");

        var languages = targetLanguages.Length == 0 ? new[] { "en" } : targetLanguages;
        var targetLangsQuery = string.Join("&to=", languages);
        
        var endpoint = _translatorEndpoint.TrimEnd('/');
        var url = $"{endpoint}/translate?api-version=3.0&to={targetLangsQuery}";

        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Ocp-Apim-Subscription-Key", _translatorKey);
        request.Headers.Add("X-ClientTraceId", Guid.NewGuid().ToString());
        
        if (!string.IsNullOrEmpty(_translatorRegion))
            request.Headers.Add("Ocp-Apim-Subscription-Region", _translatorRegion);

        var body = JsonSerializer.Serialize(new[] { new { text } });
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var jsonDoc = JsonDocument.Parse(responseBody);
            var root = jsonDoc.RootElement;

            var translations = new Dictionary<string, string>();
            for (int i = 0; i < languages.Length; i++)
            {
                var translation = root[0].GetProperty("translations")[i].GetProperty("text").GetString() ?? text;
                translations[languages[i]] = translation;
            }

            return translations;
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"Translator request failed: {ex.Message}", ex);
        }
    }
}
