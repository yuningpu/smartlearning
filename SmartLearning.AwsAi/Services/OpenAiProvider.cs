using System.Text.Json;
using OpenAI;
using OpenAI.Chat;
using SmartLearning.AwsAi.Services;

namespace SmartLearning.AwsAi.Services;

public class OpenAiProvider : IAiProvider
{
    private readonly ChatClient _client;
    private readonly string _modelId;

    public string Name => "OpenAI";

    public OpenAiProvider(OpenAIClient client, IConfiguration configuration)
    {
        _modelId = configuration["OpenAI:ModelId"] ?? "gpt-4o-mini";
        _client = client.GetChatClient(_modelId);
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt)
    {
        var response = await _client.CompleteChatAsync(
            new ChatMessage[]
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            },
            new ChatCompletionOptions
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat(),
                Temperature = 0.3f,
            });

        return response.Value.Content[0].Text;
    }
}