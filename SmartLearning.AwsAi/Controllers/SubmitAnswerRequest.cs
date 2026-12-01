using SmartLearning.AwsAi.Models;

namespace SmartLearning.AwsAi.Controllers;

public class SubmitAnswerRequest
{
    public string QuestionId { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public int Difficulty { get; set; }
    public string UserAnswer { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string SourceReference { get; set; } = string.Empty;
    public List<ReferenceLink> References { get; set; } = new();
}