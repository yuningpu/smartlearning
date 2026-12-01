namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Abstraction over a chat-completion AI provider. Each provider returns
/// raw text (expected to be JSON) for a system + user prompt.
/// </summary>
public interface IAiProvider
{
    string Name { get; }
    Task<string> CompleteAsync(string systemPrompt, string userPrompt);
}