using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using BCrypt.Net;
using SmartLearning.AwsAi.Models;
using SmartLearning.AwsAi.Services;

namespace SmartLearning.AwsAi.Controllers;

public class AccountController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly IAppLog _log;

    public AccountController(IUserRepository userRepository, IAppLog log)
    {
        _userRepository = userRepository;
        _log = log;
    }

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password)
    {
        var user = await _userRepository.GetByUsernameAsync(username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            _log.Warn("Auth", $"Failed login attempt for username {username}", "Invalid credentials");
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View();
        }

        _log.Info("Auth", $"User logged in: {user.Email} ({user.Name})", $"UserId={user.Id}");

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
        };
        if (!string.IsNullOrWhiteSpace(user.SelectedAiProvider))
            claims.Add(new Claim("SelectedAiProvider", user.SelectedAiProvider));
        if (!string.IsNullOrWhiteSpace(user.SelectedCertificationKey))
            claims.Add(new Claim("SelectedCertificationKey", user.SelectedCertificationKey));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync("Cookies", principal);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string username, string email, string name, string password)
    {
        if (await _userRepository.GetByUsernameAsync(username) != null)
        {
            _log.Warn("Auth", $"Registration rejected: username already taken {username}");
            ModelState.AddModelError(string.Empty, "Username already taken.");
            return View();
        }
        if (await _userRepository.GetByEmailAsync(email) != null)
        {
            _log.Warn("Auth", $"Registration rejected: email already registered {email}");
            ModelState.AddModelError(string.Empty, "Email already registered.");
            return View();
        }

        var user = new User
        {
            Email = email,
            Username = username,
            Name = name,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
        };
        await _userRepository.UpsertAsync(user);

        _log.Info("Auth", $"New user registered: {user.Email} ({user.Name})", $"UserId={user.Id}");

        await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
        }, "Cookies")));

        return RedirectToAction("Onboarding", "Learning");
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

        var claims = new List<Claim>(User.Claims.Where(c => c.Type != "SelectedAiProvider"))
        {
            new Claim("SelectedAiProvider", provider),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync("Cookies", principal);

        return Ok(new { provider });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "unknown";
        var name = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "unknown";
        _log.Info("Auth", $"User logged out: {email} ({name})");

        await HttpContext.SignOutAsync("Cookies");
        return RedirectToAction("Index", "Home");
    }
}
