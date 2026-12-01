# Progress

Status: ALL requirement features implemented and end-to-end verified with real AWS credentials + DynamoDB tables created.

## Done (all requirements from requirement.md)

- ✅ **.NET 10 ASP.NET Core MVC** (`SmartLearning.slnx`, `SmartLearning.AwsAi`) targeting `net10.0`. Builds cleanly with SDK 11.0.100.
- ✅ **NuGet packages**: `AWSSDK.DynamoDBv2`, `OpenAI` (v2.15), `BCrypt.Net-Next`, `Anthropic.SDK` (v5.10), `Mscc.GenerativeAI` (v3.1).
- ✅ **Configuration**: `appsettings.json` has sections for AI providers (OpenAI/Anthropic/Google), AWS region/credentials, model IDs. API keys present.
- ✅ **Data models**: `User` (`SmartLearningUsers` table), `Question` (`SmartLearningQuestions` table), `DomainMastery`, `DashboardViewModel`, `SubmitAnswerRequest`, `ReferenceLink`, `Certification`, `CertDomain`, `CertificationRegistry`, `CoverageDomainViewModel`, `CoverageViewModelContainer`.
- ✅ **Authentication**: Cookie-based auth with Register/Login/Logout (`AccountController`, views). Password hashing via BCrypt.
- ✅ **Test account**: `tester` / `password` (email `tester@smartlearning.local`) seeded into DynamoDB on startup (or kept in `InMemoryUserRepository` when no AWS keys).
- ✅ **Onboarding flow**: Questionnaire for AWS service exposure, prior certs, experience level, certification dropdown (`LearningController` Onboarding + view).
- ✅ **Dashboard**: Per-domain mastery table (attempted, correct, %, difficulty), per-certification grouping, AI-generated questions saved to DynamoDB on load. Correctly-answered questions excluded (no repeats).
- ✅ **Coverage page**: New `Coverage` action + view showing all exam domains with per-domain mastery, question counts, correct counts, mastery %, difficulty, and "Needs Improvement" highlighting. Overall mastery score shown.
- ✅ **Review page**: New `Review` action + view showing all answered questions (correct/incorrect) with explanations and reference links. Linked from Dashboard + layout nav.
- ✅ **AI Question Generation**: `IQuestionService` + `QuestionService` using `IAiProvider` abstraction. Supports OpenAI (ChatGPT, default), Anthropic (Claude), Google (Gemini) via HttpClient REST APIs. JSON-structured prompts, source attribution ("Generated"), sourceReference, reference links. Falls back to `MockAiProvider` when provider fails (quota/network).
- ✅ **AI provider per-user**: `IAiProviderFactory` resolves provider by name with per-user persistence via `SelectedAiProvider` claim stored in cookie + User model. UI switch on Dashboard lets user change provider (OpenAI/Anthropic/Google).
- ✅ **Adaptive Difficulty**: `AnswerController.Submit` tracks per-domain stats (`DomainMastery`: attempted, correct, mastery score, difficulty 1–5). Bumps difficulty up after >80% accuracy over 5+ questions, down after <40%.
- ✅ **Answer feedback**: After answering, shows correct/incorrect, explanation, source, and reference links ("Further Reading") via Bootstrap modal. Answer persisted to `SmartLearningQuestions`.
- ✅ **Multi-certification**: `CertificationRegistry` holds supported certifications (currently AWS Certified AI Practitioner with 5 domains). Dropdown in Onboarding selects certification; Dashboard groups domains by selected cert.
- ✅ **Navigation**: Layout uses a **left sidebar** (brand, Dashboard/Coverage/Review/Logs, Logout; Login/Register when unauthenticated) + main content area. Tech dark theme with high-contrast text, glassmorphism cards, neon accent buttons.
- ✅ **AI provider per-user**: `IAiProviderFactory` resolves provider by name with per-user persistence via `SelectedAiProvider` claim stored in cookie + User model. AI provider selector buttons on Dashboard page header.
- ✅ **Home page**: Marketing landing with feature cards stacked vertically (not side by side). Full width (no sidebar).
- ✅ **DynamoDB tables created**: `SmartLearningUsers` and `SmartLearningQuestions`, both PAY_PER_REQUEST, partition key `Id` (String).
- ✅ **UI polish**: Tech dark theme, sidebar layout, glassmorphism cards, neon accent buttons, card disable/enable on answer + answer feedback modal, difficulty badges (1–5) on each card.
- ✅ **Question readability**: Dark table rows with bright text for Dashboard mastery table.
- ✅ **Footer removed** from layout.
- ✅ **Header buttons**: Shortened labels (OpenAI, Claude, Gemini) to fit on one row.

## Verified end-to-end (tested with real AWS creds + DynamoDB)

Full flow tested via HTTP calls:
1. Register page → 200, antiforgery token present
2. Register new user → auto-login, redirects to Onboarding
3. Login page → 200, antiforgery token present
4. Login as tester/password → success, redirects home, "Hello, tester" shown
5. Home page after login → Dashboard/Logout links shown
6. Onboarding page → certification dropdown with "AWS Certified AI Practitioner", EC2 checkboxes present
7. Complete onboarding → success, redirects to Dashboard
8. Dashboard → shows certification name, AI provider selector (OpenAI/Anthropic/Google), questions generated (no repeats)
9. Switch AI provider to Anthropic → 200, dashboard shows Anthropic, persisted to DynamoDB (`SelectedAiProvider`)
10. Answer question → 200, Correct: true, Mastery score: 1, Difficulty: 1, Explanation returned, References returned (title/url correct)
11. Card refresh ("Next Question") → new question loads into same card (camelCase fix verified)
12. Correctly answered questions excluded from dashboard (ID + text dedupe)
13. Review page → shows answered questions with correctness, explanation, references
14. Persisted user in DynamoDB → Name: tester, CompletedOnboarding: true, SelectedAiProvider: Anthropic, SelectedCert: aws-ai-practitioner
15. Questions table → questions stored with Domain, IsAnswered, Source

## DynamoDB tables (created)

| Table | Partition key | Billing | Purpose |
|---|---|---|---|
| `SmartLearningUsers` | `Id` (String) | PAY_PER_REQUEST | Accounts, profile, selected cert/provider, per-domain mastery |
| `SmartLearningQuestions` | `Id` (String) | PAY_PER_REQUEST | Generated questions + answer history |

Created via:
```
aws dynamodb create-table --table-name SmartLearningUsers --attribute-definitions AttributeName=Id,AttributeType=S --key-schema AttributeName=Id,KeyType=HASH --billing-mode PAY_PER_REQUEST --region us-east-1
aws dynamodb create-table --table-name SmartLearningQuestions --attribute-definitions AttributeName=Id,AttributeType=S --key-schema AttributeName=Id,KeyType=HASH --billing-mode PAY_PER_REQUEST --region us-east-1
```

## GitHub

Pushed to https://github.com/yuningpu/smartlearning (master branch). `appsettings.json` (real keys) is gitignored and NOT in the repo — contributors must supply their own keys via `appsettings.example.json` or user-secrets.

## Bugs fixed this session

- NextQuestion empty-card bug: ASP.NET Core `Json()` serializes camelCase; JS read PascalCase → `undefined` → empty card. Fixed all JS property access to camelCase.
- Reference links rendered "undefined": `ref.Url`/`ref.Title` → `ref.url`/`ref.title` (camelCase).
- Correctly-answered questions repeated on dashboard: added ID + question-text dedupe so they never reappear.
- Difficulty not visible: difficulty badge (1–5) now shown on each Dashboard question card and each Review card.
- Dashboard table text too faint: Bootstrap table CSS variables overridden with `!important` to force dark bg + bright text.
- Footer overlapping cards: footer removed entirely from layout.
- Header buttons wrapping to two lines: shortened labels (OpenAI/Claude/Gemini) to fit on one row.
- Login via email: changed to username-based auth.
- Footer removed: removed from layout entirely.
- NextQuestion returned same question repeatedly: MockAiProvider returns same text for same domain+difficulty. Fixed by checking generated question text against all existing user questions before accepting, and trying higher difficulties (up to 5) until a unique question is found.

## Files changed since start

- `planning-center/requirement.md` — full requirements incl. AI provider/certification/account rules
- `planning-center/architecture.md` — architecture with AI provider table, multi-certification design
- `planning-center/progress.md` — this file
- `SmartLearning.AwsAi.csproj` — net10.0 + NuGet packages
- `appsettings.json` — AI provider + AWS config sections
- New: `Models/Certification.cs`, `Models/ReviewViewModel.cs`, `Models/CoverageViewModelContainer.cs`, `Services/IAiProvider.cs`, `Services/AiProviderFactory.cs`, `Services/AppLogService.cs`, `Services/OpenAiProvider.cs`, `Services/AnthropicProvider.cs`, `Services/GoogleProvider.cs`, `Services/MockAiProvider.cs`, `Services/MockAnthropicProvider.cs`, `Services/MockGoogleProvider.cs`, `Services/QuestionRepository.cs`, `Controllers/SubmitAnswerRequest.cs`
- Modified: `Models/User.cs`, `Models/Question.cs`, `Models/DashboardViewModel.cs`, `Program.cs`, `Controllers/AccountController.cs`, `Controllers/LearningController.cs`, `Controllers/AnswerController.cs`
- New views: `Views/Account/Login.cshtml`, `Views/Account/Register.cshtml`, `Views/Learning/Onboarding.cshtml`, `Views/Learning/Dashboard.cshtml`, `Views/Learning/Review.cshtml`, `Views/Learning/Coverage.cshtml`, `Views/Learning/Logs.cshtml`
- Modified: `Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml`
- New static: `wwwroot/css/site.css` (tech theme + sidebar layout)
- New: `.gitignore`, `appsettings.example.json`