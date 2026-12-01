namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Chooses the AI provider at request time based on the user's selection
/// (falling back to the configured default), so users can switch models from the UI.
/// </summary>
public interface IAiProviderFactory
{
    /// <summary>Available provider names (e.g. OpenAI, Anthropic, Google).</summary>
    IReadOnlyList<string> AvailableProviders { get; }

    /// <summary>The provider configured as the app default.</summary>
    string DefaultProvider { get; }

    /// <summary>True if the given provider has an API key configured.</summary>
    bool IsConfigured(string providerName);

    /// <summary>Resolve a provider by name, falling back to default / mock as needed.</summary>
    IAiProvider Resolve(string? providerName);
}