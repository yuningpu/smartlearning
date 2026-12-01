namespace SmartLearning.AwsAi.Models;

public class DashboardViewModel
{
    public User User { get; set; } = new();
    public List<Question> Questions { get; set; } = new();
    public Certification SelectedCertification { get; set; } = CertificationRegistry.Default;
}
