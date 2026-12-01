using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using SmartLearning.AwsAi.Models;
using SmartLearning.AwsAi.Services;

namespace SmartLearning.AwsAi.Controllers;

[Authorize]
public class LearningController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly IQuestionService _questionService;
    private readonly IQuestionRepository _questionRepository;

    public LearningController(IUserRepository userRepository, IQuestionService questionService, IQuestionRepository questionRepository)
    {
        _userRepository = userRepository;
        _questionService = questionService;
        _questionRepository = questionRepository;
    }

    [HttpPost]
    public async Task<IActionResult> SetAiProvider(string provider)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();

        user.SelectedAiProvider = provider;
        await _userRepository.UpsertAsync(user);

        // Refresh the auth cookie with the new claim
        var claims = new List<Claim>(User.Claims.Where(c => c.Type != "SelectedAiProvider"))
        {
            new Claim("SelectedAiProvider", provider),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync("Cookies", principal);

        return Ok(new { provider });
    }

    [HttpGet]
    public async Task<IActionResult> Onboarding()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        ViewBag.Certifications = CertificationRegistry.All.Select(c => new SelectListItem
        {
            Value = c.Key,
            Text = c.Name,
            Selected = c.Key == user.SelectedCertificationKey,
        }).ToList();

        return View(user);
    }

    [HttpPost]
    public async Task<IActionResult> Onboarding(string exposureLevel, List<string> awsServices, List<string> priorCertificates, int yearsOfExperience, string experienceLevel, string selectedCertificationKey)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        user!.AwsServicesExposed = awsServices ?? new List<string>();
        user.PriorCerts = priorCertificates ?? new List<string>();
        user.YearsOfExperience = yearsOfExperience;
        user.ExperienceLevel = experienceLevel;
        user.SelectedCertificationKey = string.IsNullOrWhiteSpace(selectedCertificationKey)
            ? CertificationRegistry.Default.Key
            : selectedCertificationKey;

        user.HasCompletedOnboarding = true;
        await _userRepository.UpsertAsync(user);

        return RedirectToAction("Dashboard", "Learning");
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        var certKey = user.SelectedCertificationKey ?? CertificationRegistry.Default.Key;
        var certification = CertificationRegistry.Get(certKey) ?? CertificationRegistry.Default;

        // Load existing questions for this user so we don't repeat correctly answered ones.
        var existingQuestions = await _questionRepository.GetByUserAsync(userId);

        var correctlyAnsweredIds = existingQuestions
            .Where(q => q.IsAnswered && q.IsCorrect)
            .Select(q => q.Id)
            .ToHashSet();
        var correctlyAnsweredTexts = existingQuestions
            .Where(q => q.IsAnswered && q.IsCorrect)
            .Select(q => q.QuestionText)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingTexts = existingQuestions
            .Select(q => q.QuestionText)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var showableExisting = existingQuestions
            .Where(q => !correctlyAnsweredIds.Contains(q.Id) && !correctlyAnsweredTexts.Contains(q.QuestionText))
            .ToList();

        var questions = new List<Question>();
        questions.AddRange(showableExisting);

        // Determine which domains already have showable questions.
        var domainsWithShowable = showableExisting
            .GroupBy(q => q.Domain)
            .ToDictionary(g => g.Key, g => g.Count());

        // Generate new questions only for domains that don't have any showable ones yet.
        foreach (var domain in certification.Domains)
        {
            var hasShowable = domainsWithShowable.TryGetValue(domain.Key, out var count) && count > 0;
            if (hasShowable) continue;

            var domainContext = $"User has experience with: {string.Join(", ", user.AwsServicesExposed)}, prior certs: {string.Join(", ", user.PriorCerts)}, experience level: {user.ExperienceLevel}.";
            Question? generated = null;
            try
            {
                generated = await _questionService.GenerateQuestionAsync(domain.Key, user.DomainMastery.FirstOrDefault(m => m.Domain == domain.Key)?.CurrentDifficulty ?? 1, domainContext);
            }
            catch
            {
                // AI provider unavailable (quota, network, etc.) -> fall back to mock question so the page still renders.
                generated = null;
            }
            if (generated == null)
            {
                var mock = new MockAiProvider("OpenAI");
                var mockContent = await mock.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.",
                    BuildMockPrompt(domain.Key, user.DomainMastery.FirstOrDefault(m => m.Domain == domain.Key)?.CurrentDifficulty ?? 1, domainContext));
                using var doc = System.Text.Json.JsonDocument.Parse(mockContent);
                var root = doc.RootElement;
                generated = new Question
                {
                    Domain = domain.Key,
                    Difficulty = user.DomainMastery.FirstOrDefault(m => m.Domain == domain.Key)?.CurrentDifficulty ?? 1,
                    QuestionText = root.GetProperty("question").GetString() ?? string.Empty,
                    Options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList(),
                    CorrectAnswer = root.GetProperty("correctAnswer").GetString() ?? string.Empty,
                    Explanation = root.GetProperty("explanation").GetString() ?? string.Empty,
                    Source = root.TryGetProperty("source", out var s) ? s.GetString() ?? "Mock" : "Mock",
                    SourceReference = root.TryGetProperty("sourceReference", out var sr) ? sr.GetString() ?? string.Empty : string.Empty,
                };
            }
            if (generated != null && !correctlyAnsweredTexts.Contains(generated.QuestionText) && !existingTexts.Contains(generated.QuestionText))
            {
                generated.UserId = user.Id;
                generated.SourceReference = string.IsNullOrWhiteSpace(generated.SourceReference) ? string.Empty : generated.SourceReference;
                try
                {
                    await _questionRepository.SaveAsync(generated);
                }
                catch
                {
                    // Best-effort persistence.
                }
                questions.Add(generated);
            }
        }

        return View(new DashboardViewModel
        {
            User = user,
            Questions = questions,
            SelectedCertification = certification,
        });
    }

    [HttpGet]
    public async Task<IActionResult> Review()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        var certKey = user.SelectedCertificationKey ?? CertificationRegistry.Default.Key;
        var certification = CertificationRegistry.Get(certKey) ?? CertificationRegistry.Default;

        var answeredQuestions = (await _questionRepository.GetByUserAsync(userId ?? string.Empty))
            .Where(q => q.IsAnswered)
            .OrderByDescending(q => q.AnsweredAt)
            .ToList();

        return View(new ReviewViewModel
        {
            User = user,
            Questions = answeredQuestions,
            SelectedCertification = certification,
        });
    }

    [HttpGet]
    public async Task<IActionResult> NextQuestion(string domain, int difficulty)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        var domainContext = $"User has experience with: {string.Join(", ", user.AwsServicesExposed)}, prior certs: {string.Join(", ", user.PriorCerts)}, experience level: {user.ExperienceLevel}.";
        Question? q = null;
        try
        {
            q = await _questionService.GenerateQuestionAsync(domain, difficulty, domainContext);
        }
        catch
        {
            q = null;
        }
        if (q == null)
        {
            var mock = new MockAiProvider("OpenAI");
            var mockContent = await mock.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.", BuildMockPrompt(domain, difficulty, domainContext));
            using var doc = System.Text.Json.JsonDocument.Parse(mockContent);
            var root = doc.RootElement;
            q = new Question
            {
                Domain = domain,
                Difficulty = difficulty,
                QuestionText = root.GetProperty("question").GetString() ?? string.Empty,
                Options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList(),
                CorrectAnswer = root.GetProperty("correctAnswer").GetString() ?? string.Empty,
                Explanation = root.GetProperty("explanation").GetString() ?? string.Empty,
                Source = root.TryGetProperty("source", out var s) ? s.GetString() ?? "Mock" : "Mock",
                SourceReference = root.TryGetProperty("sourceReference", out var sr) ? sr.GetString() ?? string.Empty : string.Empty,
            };
        }
        if (q != null)
        {
            q.UserId = user.Id;
            q.SourceReference = string.IsNullOrWhiteSpace(q.SourceReference) ? string.Empty : q.SourceReference;
            try
            {
                await _questionRepository.SaveAsync(q);
            }
            catch { /* best-effort persistence */ }
        }

        return Json(new { question = q });
    }

    private static string BuildMockPrompt(string domain, int difficulty, string context)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("You are an expert AWS Certified AI Practitioner exam tutor.");
        sb.AppendLine($"Domain: {domain}");
        sb.AppendLine($"Difficulty: {difficulty}");
        sb.AppendLine("Number of questions: 1");
        sb.AppendLine("Context about the learner:");
        sb.AppendLine(context);
        sb.AppendLine("Return strict JSON: {\"question\":\"...\",\"options\":[\"...\",\"...\",\"...\",\"...\"],\"correctAnswer\":\"...\",\"explanation\":\"...\",\"source\":\"Mock\",\"sourceReference\":\"\"}");
        sb.AppendLine("Ensure exactly 4 options and one correct answer.");
        return sb.ToString();
    }
}
