using System.Text.Json;
using OpenAI;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Resolves the AI provider per request based on user selection.
/// Keeps one instance per provider name; if no API key is configured for that
/// provider, falls back to MockAiProvider so the app keeps working offline.
/// </summary>
public class AiProviderFactory : IAiProviderFactory
{
    private readonly Dictionary<string, IAiProvider> _providers = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _defaultProvider;

    public string DefaultProvider => _defaultProvider;
    public IReadOnlyList<string> AvailableProviders { get; } = new[] { "OpenAI", "Anthropic", "Google" };

    private readonly string? _openAiKey;
    private readonly string? _anthropicKey;
    private readonly string? _googleKey;

    public AiProviderFactory(IConfiguration configuration, IHttpClientFactory httpFactory)
    {
        var config = configuration;
        _openAiKey = config["OpenAI:ApiKey"];
        _anthropicKey = config["Anthropic:ApiKey"];
        _googleKey = config["Google:ApiKey"];

        _defaultProvider = config["AI:Provider"] ?? "OpenAI";

        AddOrMock("OpenAI", () => new OpenAiProvider(new OpenAIClient(_openAiKey!), config));
        AddOrMock("Anthropic", () => new AnthropicProvider(httpFactory.CreateClient(), config));
        AddOrMock("Google", () => new GoogleProvider(httpFactory.CreateClient(), config));
    }

    public IAiProvider Resolve(string? providerName)
    {
        var name = string.IsNullOrWhiteSpace(providerName) ? _defaultProvider : providerName;
        if (_providers.TryGetValue(name, out var provider))
            return provider;

        // Unknown provider -> fall back to default
        return _providers[_defaultProvider];
    }

    public bool IsConfigured(string providerName)
    {
        return providerName switch
        {
            "OpenAI" => !string.IsNullOrWhiteSpace(_openAiKey),
            "Anthropic" => !string.IsNullOrWhiteSpace(_anthropicKey),
            "Google" => !string.IsNullOrWhiteSpace(_googleKey),
            _ => false,
        };
    }

    private void AddOrMock(string name, Func<IAiProvider> buildReal)
    {
        var key = name switch
        {
            "OpenAI" => _openAiKey,
            "Anthropic" => _anthropicKey,
            "Google" => _googleKey,
            _ => null,
        };

        _providers[name] = string.IsNullOrWhiteSpace(key)
            ? new MockAiProvider(name)
            : buildReal();
    }
}