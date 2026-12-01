using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Http;
using SmartLearning.AwsAi.Models;
using SmartLearning.AwsAi.Services;

namespace SmartLearning.AwsAi.Services;

public interface IQuestionService
{
    Task<Question?> GenerateQuestionAsync(string domain, int difficulty, string context, string? aiProvider = null);
    Task<List<Question>> GenerateQuestionsAsync(string domain, int count, int difficulty, string context, string? aiProvider = null);
}

public class QuestionService : IQuestionService
{
    private readonly IAiProviderFactory _providerFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly string _modelId;

    public QuestionService(IAiProviderFactory providerFactory, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _providerFactory = providerFactory;
        _httpContextAccessor = httpContextAccessor;
        _modelId = configuration["AI:Provider"] ?? "OpenAI";
    }

    public async Task<Question?> GenerateQuestionAsync(string domain, int difficulty, string context, string? aiProvider = null)
    {
        var providerName = aiProvider ?? GetSelectedProviderName();
        var provider = _providerFactory.Resolve(providerName);

        var prompt = BuildPrompt(domain, difficulty, context, singleQuestion: true);
        var content = await provider.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.", prompt);
        return TryParseQuestion(content, domain);
    }

    public async Task<List<Question>> GenerateQuestionsAsync(string domain, int count, int difficulty, string context, string? aiProvider = null)
    {
        var providerName = aiProvider ?? GetSelectedProviderName();
        var provider = _providerFactory.Resolve(providerName);

        var prompt = BuildPrompt(domain, difficulty, context, singleQuestion: false, count);
        var content = await provider.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.", prompt);
        return ParseJsonList(content, domain, count);
    }

    private string GetSelectedProviderName()
    {
        // Prefer the user's selected AI provider from their claims
        var user = _httpContextAccessor.HttpContext?.User;
        var claim = user?.FindFirst("SelectedAiProvider");
        return claim?.Value ?? _providerFactory.DefaultProvider;
    }

    private string BuildPrompt(string domain, int difficulty, string context, bool singleQuestion, int? count = null)
    {
        var difficultyNames = new Dictionary<int, string>
        {
            [1] = "beginner",
            [2] = "basic",
            [3] = "intermediate",
            [4] = "advanced",
            [5] = "expert",
        };
        var diffName = difficultyNames.TryGetValue(difficulty, out var n) ? n : "intermediate";
        var numQuestions = singleQuestion ? 1 : (count ?? 5);

        var sb = new StringBuilder();
        sb.AppendLine("You are an expert AWS Certified AI Practitioner exam tutor.");
        sb.AppendLine("Generate exam-style multiple choice questions.");
        sb.AppendLine();
        sb.AppendLine($"Domain: {domain}");
        sb.AppendLine($"Difficulty: {diffName} (1=beginner, 2=basic, 3=intermediate, 4=advanced, 5=expert)");
        sb.AppendLine($"Number of questions: {numQuestions}");
        sb.AppendLine();
        sb.AppendLine("Context about the learner:");
        sb.AppendLine(context);
        sb.AppendLine();
        sb.AppendLine("Return strict JSON.");
        sb.AppendLine("For a single question return: {\"question\":\"...\",\"options\":[\"...\",\"...\",\"...\",\"...\"],\"correctAnswer\":\"...\",\"explanation\":\"...\",\"source\":\"Generated\",\"sourceReference\":\"\"}");
        sb.AppendLine("For multiple: {\"questions\":[{\"question\":\"...\",\"options\":[\"...\",\"...\",\"...\",\"...\"],\"correctAnswer\":\"...\",\"explanation\":\"...\",\"source\":\"Generated\",\"sourceReference\":\"\"}]}");
        sb.AppendLine("Use source \"Generated\" for AI-created questions.");
        sb.AppendLine("Ensure exactly 4 options and one correct answer.");

        return sb.ToString();
    }

    private Question? TryParseQuestion(string content, string domain)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        content = ExtractJson(content);

        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        var q = new Question { Domain = domain, Source = "Generated" };

        JsonElement obj = root.ValueKind == JsonValueKind.Array ? root[0] : root;
        q.QuestionText = obj.GetProperty("question").GetString() ?? string.Empty;
        q.Options = obj.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList();
        q.CorrectAnswer = obj.GetProperty("correctAnswer").GetString() ?? string.Empty;
        q.Explanation = obj.GetProperty("explanation").GetString() ?? string.Empty;
        q.Source = obj.TryGetProperty("source", out var src) ? src.GetString() ?? "Generated" : "Generated";
        q.SourceReference = obj.TryGetProperty("sourceReference", out var srcRef) ? srcRef.GetString() ?? string.Empty : string.Empty;

        if (obj.TryGetProperty("references", out var refs) && refs.ValueKind == JsonValueKind.Array)
        {
            q.References = refs.EnumerateArray().Select(r => new ReferenceLink
            {
                Title = r.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                Url = r.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty
            }).ToList();
        }

        return q;
    }

    private List<Question> ParseJsonList(string content, string domain, int expectedCount)
    {
        var questions = new List<Question>();
        if (string.IsNullOrWhiteSpace(content)) return questions;

        content = ExtractJson(content);

        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        JsonElement array;
        if (root.ValueKind == JsonValueKind.Array) {
            array = root;
        } else if (root.TryGetProperty("questions", out var arrProp)) {
            array = arrProp;
        } else if (root.TryGetProperty("question", out _)) {
            array = JsonDocument.Parse(JsonSerializer.Serialize(new { questions = new[] { root } })).RootElement.GetProperty("questions");
        } else {
            array = root.GetProperty("questions");
        }
        var count = 0;
        foreach (var el in array.EnumerateArray())
        {
            var q = new Question { Domain = domain, Source = "Generated" };
            q.QuestionText = el.GetProperty("question").GetString() ?? string.Empty;
            q.Options = el.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList();
            q.CorrectAnswer = el.GetProperty("correctAnswer").GetString() ?? string.Empty;
            q.Explanation = el.GetProperty("explanation").GetString() ?? string.Empty;
            q.Source = el.TryGetProperty("source", out var src) ? src.GetString() ?? "Generated" : "Generated";
            q.SourceReference = el.TryGetProperty("sourceReference", out var srcRef) ? srcRef.GetString() ?? string.Empty : string.Empty;

            if (el.TryGetProperty("references", out var refs) && refs.ValueKind == JsonValueKind.Array)
            {
                q.References = refs.EnumerateArray().Select(r => new ReferenceLink
                {
                    Title = r.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                    Url = r.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty
                }).ToList();
            }

            questions.Add(q);
            count++;
            if (count >= expectedCount) break;
        }

        return questions;
    }

    private static string ExtractJson(string content)
    {
        content = content.Trim();

        // Strip markdown code fences if present
        if (content.StartsWith("```"))
        {
            var firstNewline = content.IndexOf('\n');
            var lastFence = content.LastIndexOf("```");
            if (firstNewline > 0 && lastFence > firstNewline)
                content = content.Substring(firstNewline + 1, lastFence - firstNewline - 1).Trim();
        }

        return content;
    }
}
