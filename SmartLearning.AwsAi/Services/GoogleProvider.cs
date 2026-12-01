using System.Net.Http.Json;
using System.Text.Json;

namespace SmartLearning.AwsAi.Services;

public class GoogleProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly string _modelId;
    private readonly string _apiKey;

    public string Name => "Google";

    public GoogleProvider(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _modelId = configuration["Google:ModelId"] ?? "gemini-1.5-flash";
        _apiKey = configuration["Google:ApiKey"] ?? string.Empty;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt)
    {
        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = systemPrompt + "\n\n" + userPrompt } } }
            },
            generationConfig = new { temperature = 0.3, maxOutputTokens = 4096 }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{_modelId}:generateContent?key={_apiKey}");
        request.Content = JsonContent.Create(payload);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        return text ?? string.Empty;
    }
}