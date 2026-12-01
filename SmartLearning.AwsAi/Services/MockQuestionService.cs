using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// Mock question service for local development when OpenAI API key is not configured.
/// Returns realistic AWS AI Practitioner exam-style questions so the full UI flow can be tested offline.
/// </summary>
public class MockQuestionService : IQuestionService
{
    private static readonly List<(string Domain, string Text, List<string> Options, string Correct, string Explanation, string SourceReference)> _questions =
    [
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
    ];

    public Task<Question?> GenerateQuestionAsync(string domain, int difficulty, string context, string? aiProvider = null)
    {
        return GenerateQuestionsAsync(domain, 1, difficulty, context, aiProvider).ContinueWith(t => t.Result.FirstOrDefault());
    }

    public Task<List<Question>> GenerateQuestionsAsync(string domain, int count, int difficulty, string context, string? aiProvider = null)
    {
        var questions = new List<Question>();
        for (int i = 0; i < count; i++)
        {
            var q = GenerateQuestionFromList(domain, difficulty);
            if (q != null) questions.Add(q);
        }
        return Task.FromResult(questions);
    }

    private Question? GenerateQuestionFromList(string domain, int difficulty)
    {
        var match = _questions.FirstOrDefault(q => q.Domain == domain);
        if (match == default) match = _questions[0];

        return new Question
        {
            Id = Guid.NewGuid().ToString(),
            Domain = domain,
            Difficulty = difficulty,
            QuestionText = match.Text,
            Options = match.Options,
            CorrectAnswer = match.Correct,
            Explanation = match.Explanation,
            Source = "Mock",
            SourceReference = match.SourceReference,
            References = match.SourceReference != "" ? new List<ReferenceLink>
            {
                new ReferenceLink { Title = "AWS Documentation", Url = match.SourceReference }
            } : new List<ReferenceLink>()
        };
    }
}
