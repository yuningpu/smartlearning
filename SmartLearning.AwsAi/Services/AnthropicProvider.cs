using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartLearning.AwsAi.Services;

public class AnthropicProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly string _modelId;
    private readonly string _apiKey;

    public string Name => "Anthropic";

    public AnthropicProvider(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _modelId = configuration["Anthropic:ModelId"] ?? "claude-3-5-sonnet-20240620";
        _apiKey = configuration["Anthropic:ApiKey"] ?? string.Empty;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt)
    {
        var payload = new
        {
            model = _modelId,
            max_tokens = 4096,
            temperature = 0.3,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userPrompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
        request.Headers.Add("x-api-key", _apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = JsonContent.Create(payload);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
        return text ?? string.Empty;
    }
}