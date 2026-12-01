# Architecture

## Overview

An ASP.NET Core MVC web application targeting **.NET 10** (`net10.0`). MVC with Razor views, server-side rendered.

- **Controllers**: `HomeController`, `AccountController` (auth), `LearningController` (onboarding, dashboard), `AnswerController` (submit answers).
- **Models**: `User`, `DomainMastery`, `Question`, `DashboardViewModel`, `SubmitAnswerRequest`, `ExamDomains` (5 official AWS AI Practitioner exam domains).
- **Views**: Razor views under `Views/Home`, `Views/Account`, `Views/Learning`; layout uses `_Layout.cshtml`.
- **Static assets**: Served from `wwwroot` via `app.MapStaticAssets()` (.NET 10+ static asset pipeline).
- **Data storage**: AWS DynamoDB via `UserRepository` (IDynamoDBContext). Falls back to `InMemoryUserRepository` for local dev when DynamoDB isn't configured.
- **Authentication**: Cookie-based auth via `CookieAuthenticationDefaults.AuthenticationScheme`. Register/Login/Logout flows. Test account seeded: username "tester", password "password" (email: tester@smartlearning.local).

## AI Providers

Three AI providers are supported, configurable via `appsettings.json`:

| Provider | Default Model | Notes |
|----------|---------------|-------|
| OpenAI (ChatGPT) | gpt-4o-mini | Default |
| Anthropic (Claude) | claude-3-5-sonnet-20240620 | Alternative |
| Google (Gemini) | gemini-1.5-flash | Alternative |

Each provider requires its own API key in `appsettings.json`. The app defaults to OpenAI (ChatGPT) but can be switched per configuration.

```json
{
  "AI": { "Provider": "OpenAI" },
  "OpenAI": { "ApiKey": "sk-...", "ModelId": "gpt-4o-mini" },
  "Anthropic": { "ApiKey": "sk-ant-...", "ModelId": "claude-3-5-sonnet-20240620" },
  "Google": { "ApiKey": "AIza...", "ModelId": "gemini-1.5-flash" },
  "AWS": { "Region": "us-east-1", "AccessKey": "AKIA...", "SecretKey": "..." }
}
```

## AI Question Generation

- `IQuestionService` abstracts the provider implementation. `OpenAIQuestionService` uses OpenAI's `ChatClient`.
- Questions are generated via structured prompts; responses come back as strict JSON with `question`, `options`, `correctAnswer`, `explanation`, `source`, `sourceReference`, and optional `references`.
- Source attribution tracks whether a question is "Generated" (AI-created) or from another source, with an optional source reference URL.
- Reference links: optional per question, shown to users as "Further Reading" after they answer.
- Fallback: `MockQuestionService` used when no API key is configured (local development/testing).

## Adaptive Difficulty

- `AnswerController.Submit` tracks per-domain stats (`DomainMastery`: attempted, correct, mastery score, current difficulty 1-5).
- Difficulty bumps up after >80% accuracy over 5+ questions, down after <40%.
- Dashboard feeds per-domain difficulty to question generation so questions adapt to user progress.

## Configuration

- `appsettings.json`: Logging, AllowedHosts, AI providers (OpenAI/Anthropic/Google), AWS region/credentials.
- Secrets can also be set via user-secrets or environment variables.

## Deployment

- Currently localhost only via Kestrel.
- No load balancer, CI/CD, or external hosting configured.
- Matches requirement: "No load balancer, deployment server, etc. are needed."