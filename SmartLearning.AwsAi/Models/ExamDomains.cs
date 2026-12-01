namespace SmartLearning.AwsAi.Models;

/// <summary>
/// The official AWS Certified AI Practitioner exam domains.
/// Weights come from the published exam guide.
/// </summary>
public static class ExamDomains
{
    public record DomainInfo(string Key, string Title, int Weight);

    public static readonly IReadOnlyList<DomainInfo> All = new List<DomainInfo>
    {
        new("fundamentals", "Fundamentals of AI and ML", 20),
        new("generative-ai", "Fundamentals of Generative AI", 24),
        new("foundation-models", "Applications of Foundation Models", 28),
        new("responsible-ai", "Guidelines for Responsible AI", 14),
        new("security", "Security, Compliance, and Governance for AI Solutions", 14),
    };

    public static string TitleFor(string key) =>
        All.FirstOrDefault(d => d.Key == key)?.Title ?? key;

    public static int WeightFor(string key) =>
        All.FirstOrDefault(d => d.Key == key)?.Weight ?? 0;
}