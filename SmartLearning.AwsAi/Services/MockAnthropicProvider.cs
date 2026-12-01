using System.Text.Json;
using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Mock AI provider for Anthropic (Claude) when API key is not configured or SDK is unavailable.
/// Returns predefined AWS AI Practitioner exam-style questions so the full UI flow can be tested offline.
/// </summary>
public class MockAnthropicProvider : IAiProvider
{
    public string Name => "Anthropic";

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt)
    {
        // Extract domain from user prompt
        var domainLine = userPrompt.Split('\n').FirstOrDefault(l => l.StartsWith("Domain:"));
        var domain = domainLine?.Split(':')[1].Trim() ?? "fundamentals";

        var questions = new (string Domain, string Text, List<string> Options, string Correct, string Explanation, string SourceReference)[]
        {
            (
                "fundamentals",
                "Which of the following is a supervised machine learning task?",
                ["Clustering customers by purchasing behavior", "Predicting house prices based on features", "Dimensionality reduction of gene data", "Anomaly detection in server logs"],
                "Predicting house prices based on features",
                "Supervised learning uses labeled data to predict outcomes. Regression (predicting house prices) is a classic supervised task.",
                ""
            ),
            (
                "generative-ai",
                "What is the primary purpose of prompt engineering in generative AI?",
                ["To increase model size", "To guide the model toward desired outputs", "To reduce training data", "To delete model parameters"],
                "To guide the model toward desired outputs",
                "Prompt engineering shapes inputs so the model produces more accurate, relevant outputs.",
                ""
            ),
            (
                "foundation-models",
                "Which AWS service provides access to foundation models via API?",
                ["Amazon Bedrock", "Amazon EC2", "AWS Lambda", "Amazon S3"],
                "Amazon Bedrock",
                "Amazon Bedrock offers foundation models from leading AI startups and Amazon through a unified API.",
                "https://docs.aws.amazon.com/bedrock/latest/userguide/what-is-bedrock.html"
            ),
            (
                "responsible-ai",
                "Which principle addresses fairness in AI models?",
                ["Transparency", "Fairness", "Reliability", "Privacy"],
                "Fairness",
                "Fairness ensures AI systems treat individuals and groups equitably without bias.",
                ""
            ),
            (
                "security",
                "Which AWS service helps detect and respond to security threats in AI workloads?",
                ["Amazon GuardDuty", "Amazon S3", "Amazon Route 53", "AWS Glue"],
                "Amazon GuardDuty",
                "GuardDuty provides intelligent threat detection across AWS accounts and workloads.",
                "https://docs.aws.amazon.com/guardduty/latest/ug/what-is-guardduty.html"
            )
        };

        var d = domain?.Trim() ?? "fundamentals";
        var match = questions.FirstOrDefault(q => q.Domain == d);
        if (match == default) match = questions[0];

        var response = new
        {
            question = match.Text,
            options = match.Options,
            correctAnswer = match.Correct,
            explanation = match.Explanation,
            source = "Mock",
            sourceReference = match.SourceReference,
            references = match.SourceReference != "" ? new List<object> { new { Title = "AWS Documentation", Url = match.SourceReference } } : new List<object>()
        };

        return JsonSerializer.Serialize(response);
    }
}