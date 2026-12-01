using Amazon.DynamoDBv2.DataModel;

namespace SmartLearning.AwsAi.Models;

[DynamoDBTable("SmartLearningUsers")]
public class User
{
    [DynamoDBHashKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool HasCompletedOnboarding { get; set; }
    public List<string> AwsServicesExposed { get; set; } = new();
    public List<string> PriorCerts { get; set; } = new();
    public int YearsOfExperience { get; set; }
    public string ExperienceLevel { get; set; } = "Beginner";
    public string? SelectedCertificationKey { get; set; }
    public string? SelectedAiProvider { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<DomainMastery> DomainMastery { get; set; } = new();
    // Per-domain question preferences (include/exclude + minimum difficulty).
    public List<DomainPreference> DomainPreferences { get; set; } = new();
}

public class DomainMastery
{
    public string Domain { get; set; } = string.Empty;
    public int QuestionsAttempted { get; set; }
    public int QuestionsCorrect { get; set; }
    public int CurrentDifficulty { get; set; } = 1; // 1-5 scale
    public double MasteryScore { get; set; } // 0.0 to 1.0
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

public class DomainPreference
{
    public string Domain { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int MinDifficulty { get; set; } = 1; // 1-5; questions below this are excluded
}