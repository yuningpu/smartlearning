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
    private readonly IAppLog _log;

    public LearningController(IUserRepository userRepository, IQuestionService questionService, IQuestionRepository questionRepository, IAppLog log)
    {
        _userRepository = userRepository;
        _questionService = questionService;
        _questionRepository = questionRepository;
        _log = log;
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

        _log.Info("Settings", $"User switched AI provider to {provider}", $"UserId={user.Id}");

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

        _log.Info("Onboarding", $"User completed onboarding: {user.Email}", $"UserId={user.Id}, Cert={user.SelectedCertificationKey}, ExpLevel={user.ExperienceLevel}");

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

        // Per-domain preferences (default: enabled, min difficulty 1).
        DomainPreference Pref(string key) => user.DomainPreferences.FirstOrDefault(p => p.Domain == key)
            ?? new DomainPreference { Domain = key, IsEnabled = true, MinDifficulty = 1 };

        var correctlyAnsweredIds = existingQuestions
            .Where(q => q.IsAnswered && q.IsCorrect)
            .Select(q => q.Id)
            .ToHashSet();
        var correctlyAnsweredTexts = existingQuestions
            .Where(q => q.IsAnswered && q.IsCorrect)
            .Select(q => q.QuestionText)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var showableExisting = existingQuestions
            .Where(q => !correctlyAnsweredIds.Contains(q.Id))
            .Where(q => Pref(q.Domain).IsEnabled && q.Difficulty >= Pref(q.Domain).MinDifficulty)
            .ToList();

        var questions = new List<Question>();
        questions.AddRange(showableExisting);

        // Determine which domains already have showable questions.
        var domainsWithShowable = showableExisting
            .GroupBy(q => q.Domain)
            .ToDictionary(g => g.Key, g => g.Count());

        // Generate fresh questions for enabled domains that don't have any showable ones yet.
        var generatedTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var domain in certification.Domains)
        {
            var pref = Pref(domain.Key);
            if (!pref.IsEnabled) continue; // user unchecked this domain

            var hasShowable = domainsWithShowable.TryGetValue(domain.Key, out var count) && count > 0;
            if (hasShowable) continue;

            var domainContext = $"User has experience with: {string.Join(", ", user.AwsServicesExposed)}, prior certs: {string.Join(", ", user.PriorCerts)}, experience level: {user.ExperienceLevel}.";
            // Respect both the adaptive current difficulty and the user's minimum difficulty.
            int adaptiveDifficulty = user.DomainMastery.FirstOrDefault(m => m.Domain == domain.Key)?.CurrentDifficulty ?? 1;
            int startDifficulty = Math.Max(pref.MinDifficulty, adaptiveDifficulty);

            Question? generated = null;
            // Try the starting difficulty first, then harder ones, so mastered users get fresh questions.
            for (int diff = startDifficulty; diff <= 5; diff++)
            {
                Question? candidate = null;
                try
                {
                    candidate = await _questionService.GenerateQuestionAsync(domain.Key, diff, domainContext);
                }
                catch
                {
                    candidate = null;
                }
                if (candidate == null)
                {
                    var mock = new MockAiProvider("OpenAI");
                    var mockContent = await mock.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.",
                        BuildMockPrompt(domain.Key, diff, domainContext));
                    using var doc = System.Text.Json.JsonDocument.Parse(mockContent);
                    var root = doc.RootElement;
                    candidate = new Question
                    {
                        Domain = domain.Key,
                        Difficulty = diff,
                        QuestionText = root.GetProperty("question").GetString() ?? string.Empty,
                        Options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList(),
                        CorrectAnswer = root.GetProperty("correctAnswer").GetString() ?? string.Empty,
                        Explanation = root.GetProperty("explanation").GetString() ?? string.Empty,
                        Source = root.TryGetProperty("source", out var s) ? s.GetString() ?? "Mock" : "Mock",
                        SourceReference = root.TryGetProperty("sourceReference", out var sr) ? sr.GetString() ?? string.Empty : string.Empty,
                    };
                }
                if (candidate != null && !correctlyAnsweredTexts.Contains(candidate.QuestionText) && generatedTexts.Add(candidate.QuestionText))
                {
                    generated = candidate;
                    generated.Difficulty = diff;
                    break;
                }
            }

            if (generated != null && generatedTexts.Add(generated.QuestionText))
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

        _log.Info("Dashboard", $"User viewed dashboard: {user.Email}", $"QuestionsGenerated={questions.Count}, Cert={certKey}");

        return View(new DashboardViewModel
        {
            User = user,
            Questions = questions,
            SelectedCertification = certification,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDomainPreferences(IFormCollection form)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        var certKey = user.SelectedCertificationKey ?? CertificationRegistry.Default.Key;
        var certification = CertificationRegistry.Get(certKey) ?? CertificationRegistry.Default;

        var prefs = new List<DomainPreference>();
        foreach (var domain in certification.Domains)
        {
            var enabled = form.ContainsKey($"enabled_{domain.Key}");
            var minDiff = int.TryParse(form[$"minDiff_{domain.Key}"].ToString(), out var md) ? md : 1;
            if (minDiff < 1) minDiff = 1;
            if (minDiff > 5) minDiff = 5;

            prefs.Add(new DomainPreference
            {
                Domain = domain.Key,
                IsEnabled = enabled,
                MinDifficulty = minDiff,
            });
        }

        user.DomainPreferences = prefs;
        await _userRepository.UpsertAsync(user);

        _log.Info("Settings", $"User updated domain preferences", $"UserId={user.Id}");

        return RedirectToAction("Dashboard");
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
    public IActionResult Logs()
    {
        var entries = _log.Entries;
        return View(entries);
    }

    [HttpGet]
    public async Task<IActionResult> Coverage()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId!);
        if (user == null) return NotFound();

        var certKey = user.SelectedCertificationKey ?? CertificationRegistry.Default.Key;
        var certification = CertificationRegistry.Get(certKey) ?? CertificationRegistry.Default;

        var coverage = certification.Domains.Select(domain =>
        {
            var mastery = user.DomainMastery.FirstOrDefault(m => m.Domain == domain.Key) ?? new DomainMastery { Domain = domain.Key };
            var pct = mastery.QuestionsAttempted > 0 ? (double)mastery.QuestionsCorrect / mastery.QuestionsAttempted * 100 : 0;
            var needsImprovement = mastery.QuestionsAttempted >= 3 && pct < 70;

            return new CoverageDomainViewModel
            {
                Domain = domain,
                DomainKey = domain.Key,
                QuestionsAttempted = mastery.QuestionsAttempted,
                QuestionsCorrect = mastery.QuestionsCorrect,
                MasteryPercentage = pct,
                MasteryScore = mastery.QuestionsAttempted > 0 ? mastery.MasteryScore : 0,
                NeedsImprovement = needsImprovement,
                Difficulty = mastery.CurrentDifficulty,
            };
        }).OrderByDescending(c => c.NeedsImprovement).ThenByDescending(c => c.MasteryPercentage).ToList();

        return View(new CoverageViewModelContainer
        {
            User = user,
            Certification = certification,
            Coverage = coverage,
            OverallAttempted = coverage.Sum(c => c.QuestionsAttempted),
            OverallCorrect = coverage.Sum(c => c.QuestionsCorrect),
            OverallPercentage = coverage.Count > 0 ? coverage.Average(c => c.MasteryPercentage) : 0,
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

        // Respect the user's minimum difficulty for this domain.
        var pref = user.DomainPreferences.FirstOrDefault(p => p.Domain == domain);
        int startDifficulty = Math.Max(difficulty, pref?.MinDifficulty ?? 1);

        // Get all existing question texts for this user to avoid repeating
        var existingQuestions = await _questionRepository.GetByUserAsync(userId);
        var existingTexts = existingQuestions
            .Select(q => q.QuestionText)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Question? q = null;
        // Try the starting difficulty first, then harder ones, so mastered users get fresh questions
        for (int diff = startDifficulty; diff <= 5; diff++)
        {
            Question? candidate = null;
            try
            {
                candidate = await _questionService.GenerateQuestionAsync(domain, diff, domainContext);
            }
            catch
            {
                candidate = null;
            }
            if (candidate == null)
            {
                var mock = new MockAiProvider("OpenAI");
                var mockContent = await mock.CompleteAsync("You are an expert AWS Certified AI Practitioner exam tutor.", BuildMockPrompt(domain, diff, domainContext));
                using var doc = System.Text.Json.JsonDocument.Parse(mockContent);
                var root = doc.RootElement;
                candidate = new Question
                {
                    Domain = domain,
                    Difficulty = diff,
                    QuestionText = root.GetProperty("question").GetString() ?? string.Empty,
                    Options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? string.Empty).ToList(),
                    CorrectAnswer = root.GetProperty("correctAnswer").GetString() ?? string.Empty,
                    Explanation = root.GetProperty("explanation").GetString() ?? string.Empty,
                    Source = root.TryGetProperty("source", out var s) ? s.GetString() ?? "Mock" : "Mock",
                    SourceReference = root.TryGetProperty("sourceReference", out var sr) ? sr.GetString() ?? string.Empty : string.Empty,
                };
            }

            if (candidate != null && !existingTexts.Contains(candidate.QuestionText))
            {
                q = candidate;
                q.Difficulty = diff;
                break;
            }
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

            _log.Info("Question", $"Generated next question for {domain} (difficulty {q.Difficulty})", $"UserId={userId}, QuestionId={q.Id}");

            return Json(new { question = q });
        }

        return Json(new { question = (Question?)null });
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
