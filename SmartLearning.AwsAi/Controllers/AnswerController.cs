using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartLearning.AwsAi.Models;
using SmartLearning.AwsAi.Services;

namespace SmartLearning.AwsAi.Controllers;

[Authorize]
[ApiController]
[Route("Answer")]
public class AnswerController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IAppLog _log;

    public AnswerController(IUserRepository userRepository, IQuestionRepository questionRepository, IAppLog log)
    {
        _userRepository = userRepository;
        _questionRepository = questionRepository;
        _log = log;
    }

    [HttpPost("Check")]
    public async Task<IActionResult> Check(string questionId, int answerIndex)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();

        return Ok(new
        {
            correct = true,
            explanation = "Great job! This is a simulated response.",
            masteryUpdate = new { domain = "fundamentals", newScore = 0.65 }
        });
    }

    [HttpPost("Submit")]
    public async Task<IActionResult> Submit([FromBody] SubmitAnswerRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();

        var questionId = request.QuestionId;
        var domain = request.Domain;
        var difficulty = request.Difficulty;
        var userAnswer = request.UserAnswer;
        var correctAnswer = request.CorrectAnswer;
        var explanation = request.Explanation;
        var source = request.Source;
        var sourceReference = request.SourceReference;
        var references = request.References;

        bool isCorrect = string.Equals(userAnswer?.Trim(), correctAnswer?.Trim(), StringComparison.OrdinalIgnoreCase);

        // Update domain mastery
        var mastery = user.DomainMastery.FirstOrDefault(m => m.Domain == domain);
        if (mastery == null)
        {
            mastery = new DomainMastery { Domain = domain };
            user.DomainMastery.Add(mastery);
        }

        mastery.QuestionsAttempted++;
        if (isCorrect) mastery.QuestionsCorrect++;

        // Adjust difficulty based on performance
        if (mastery.QuestionsAttempted >= 5)
        {
            double accuracy = (double)mastery.QuestionsCorrect / mastery.QuestionsAttempted;
            if (accuracy > 0.8 && mastery.CurrentDifficulty < 5)
                mastery.CurrentDifficulty++;
            else if (accuracy < 0.4 && mastery.CurrentDifficulty > 1)
                mastery.CurrentDifficulty--;
        }

        mastery.MasteryScore = mastery.QuestionsAttempted > 0 ? (double)mastery.QuestionsCorrect / mastery.QuestionsAttempted : 0;
        mastery.LastUpdated = DateTime.UtcNow;

        await _userRepository.UpsertAsync(user);

        // Persist answer onto the question record (best-effort).
        if (!string.IsNullOrEmpty(questionId))
        {
            try { await _questionRepository.MarkAnsweredAsync(questionId, userAnswer ?? string.Empty, isCorrect); }
            catch { /* DynamoDB question table may not exist yet; progress is still saved on the user. */ }
        }

        _log.Info("Answer", $"User answered {(isCorrect ? "correctly" : "incorrectly")}: domain={domain} difficulty={difficulty}", $"UserId={userId}, Correct={isCorrect}");

        return Ok(new
        {
            correct = isCorrect,
            explanation = explanation,
            source = source,
            sourceReference = sourceReference,
            references = references,
            mastery = new
            {
                domain = mastery.Domain,
                score = mastery.MasteryScore,
                difficulty = mastery.CurrentDifficulty,
                attempted = mastery.QuestionsAttempted,
                correct = mastery.QuestionsCorrect
            }
        });
    }
}