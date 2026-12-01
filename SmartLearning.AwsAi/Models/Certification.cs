using System.Text.Json.Serialization;

namespace SmartLearning.AwsAi.Models;

/// <summary>
/// A certification exam the user can prepare for.
/// To add a new certification in the future, just add a new entry here
/// (and wire it up in CertificationRegistry).
/// </summary>
public class Certification
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty; // AWS, Google, Microsoft, etc.
    public List<CertDomain> Domains { get; set; } = new();
    public int PassingScorePercent { get; set; } = 70;
}

/// <summary>
/// One topic/domain within a certification exam.
/// </summary>
public class CertDomain
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Weight { get; set; } // percentage weight on exam
}

/// <summary>
/// Registry of all supported certifications.
/// Add new certifications here to expand scope.
/// </summary>
public static class CertificationRegistry
{
    private static readonly List<Certification> _certifications = new()
    {
        new Certification
        {
            Key = "aws-ai-practitioner",
            Name = "AWS Certified AI Practitioner",
            Description = "Learn core AI/ML concepts and AWS AI services to pass the AWS Certified AI Practitioner (AIF-C01) exam.",
            Provider = "Amazon Web Services",
            PassingScorePercent = 70,
            Domains = new List<CertDomain>
            {
                new() { Key = "fundamentals", Title = "Fundamentals of AI and ML", Weight = 20 },
                new() { Key = "generative-ai", Title = "Fundamentals of Generative AI", Weight = 24 },
                new() { Key = "foundation-models", Title = "Applications of Foundation Models", Weight = 28 },
                new() { Key = "responsible-ai", Title = "Guidelines for Responsible AI", Weight = 14 },
                new() { Key = "security", Title = "Security, Compliance, and Governance for AI Solutions", Weight = 14 },
            },
        },
    };

    public static IReadOnlyList<Certification> All => _certifications.AsReadOnly();

    public static Certification? Get(string key) =>
        _certifications.FirstOrDefault(c => c.Key == key);

    public static Certification Default =>
        _certifications.First(); // AWS AI Practitioner by default

    public static IReadOnlyList<CertDomain> DomainsFor(string certKey) =>
        Get(certKey)?.Domains ?? Default.Domains;
}
