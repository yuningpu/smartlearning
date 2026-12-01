using Amazon.DynamoDBv2.DataModel;

namespace SmartLearning.AwsAi.Models;

[DynamoDBTable("SmartLearningQuestions")]
public class Question
{
    [DynamoDBHashKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    [DynamoDBProperty("UserId")]
    public string UserId { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public int Difficulty { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public string CorrectAnswer { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string Source { get; set; } = "Generated";
    public string SourceReference { get; set; } = string.Empty;
    public List<ReferenceLink> References { get; set; } = new();
    public bool IsAnswered { get; set; }
    public string? UserAnswer { get; set; }
    public bool IsCorrect { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AnsweredAt { get; set; }
}

public class QuestionGenerationRequest
{
    public string Domain { get; set; } = string.Empty;
    public int Difficulty { get; set; } = 1;
    public string Context { get; set; } = string.Empty;
}

public class ReferenceLink
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}