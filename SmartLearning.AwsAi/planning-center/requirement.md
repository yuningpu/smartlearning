# Requirement

## Overview

In this project, I want to create a learning tool for users to learn, with the goal to pass AWS Certified AI Practitioner certification exam.

The app is a **.NET 10 C# MVC application** (server-side rendered Razor views — **not** a single-page application), running on **localhost only**. No load balancer, deployment server, etc. are needed.

The server layer has access to AI models (ChatGPT/OpenAI, Claude/Anthropic, Gemini/Google) through API keys. The server also has access to AWS through an access key. If data needs to be saved, consider AWS DynamoDB to save on cost.

## Test account

A test account should exist with:
- **Username:** `tester`
- **Password:** `password`
- **Email:** `tester@smartlearning.local`

## Layout

- **Sidebar** (left, fixed): app brand/logo, navigation links (Home, Dashboard, Coverage, Review Answered, Logs when logged in; Login/Register when not), user greeting.
- **Main content** (right): page header with title + AI provider switch buttons, page content.
- **Theme**: dark tech theme with high-contrast text, glassmorphism cards, neon accent colors.
- **Home page**: no sidebar (full width).
- **Login page**: no sidebar (full width).
- **No footer** on any page.

## Pages

### 1. Home page (landing)
- Public landing page introducing the app and its purpose.
- Clear calls to action: Register / Login.
- After login, personalized greeting ("Hi, [name]!") and link to Dashboard.
- Cards stacked vertically (not side by side).

### 2. Account (Login / Register)
- **Login**: existing users sign in with **username** + password. Passwords are hashed (BCrypt).
- **Register**: new users create an account (username, email, name, password). Duplicate username or email rejected.
- After successful login/register, the user is redirected to Onboarding (if not completed) or Dashboard.
- Cookie-based authentication; user's selected AI model persists across logins.

### 3. Onboarding (profile questionnaire)
- Page to collect the user's experience:
  - Certification exam to prepare for (dropdown; currently only "AWS Certified AI Practitioner", designed for easy future expansion).
  - Exposure to different AWS services (multi-select).
  - Prior AWS certificates (multi-select, includes Professional level: Solutions Architect Professional, DevOps Engineer Professional).
  - Years of experience.
  - Experience level (Beginner / Intermediate / Advanced).
- On completion, the user is redirected to the Dashboard.

### 4. Dashboard (Today's Challenge)
- Shows the user's name and the certification they are preparing for.
- Per-exam-domain mastery table: weight, attempted, correct, mastery %, current difficulty (1–5). High-contrast text (dark bg, bright text).
- Practice questions tailored to the user's current level and selected certification domain(s).
- Each question: text, 4 multiple-choice options, difficulty badge (1–5).
- User selects an answer and clicks "Check Answer".
- After answering:
  - Result (Correct / Incorrect) is shown.
  - **Explanation (reasoning)** is provided.
  - **Source and reference links** ("Further Reading") are provided.
  - Domain mastery is updated (attempted, correct, score, difficulty).
- Adaptive difficulty: difficulty bumps up after >80% accuracy over 5+ questions, down after <40%.
- **Correctly-answered questions do not reappear** on the dashboard (fresh questions are generated instead).
- **"Next Question"** loads a new question into the same card without a full page reload.
- **AI provider selector**: user can switch between ChatGPT (default), Claude (Anthropic), and Gemini (Google). The choice is persisted per-user.
- High-contrast text for readability on dark cards.

### 5. Coverage page
- Lists all topics/domains covered by the exam.
- Shows the user's mastery (as a score/percentage) per domain.
- Highlights **areas that need improvement** (mastery below 70% after at least 3 attempts).
- Shows overall mastery score.

### 6. Review page
- Lists all questions the user has answered (both correctly and incorrectly).
- For each question: the question text, the user's answer, the correct answer, the explanation, and reference links.
- **Difficulty badge (1–5)** shown per question.
- Grouped per certification domain.
- Linked from Dashboard and the navigation bar.

### 7. Logs page
- Application event log (newest first): login/register/logout, onboarding completion, dashboard views, AI provider switches, question generation, answer submission.
- Level badge (INFO/WARN/ERROR), category, timestamp (UTC), message, detail.
- Stored in-memory; cleared on restart.
- Linked from navigation bar.
- High-contrast text for readability on dark table rows.

### 8. AI model selection
- The user must be able to choose the AI model/provider from **ChatGPT**, **Gemini** (Google), and **Claude** (Anthropic).
- Default to **ChatGPT** (OpenAI).
- Access to these three AI models is provided by **API key** (configured per provider).
- The AI provider must be changeable by the user via a **button/switch on the page**.
- The user's selected AI model must be **persisted**; when the user logs in again, the same AI model should remain selected.
- Button labels: OpenAI, Claude, Gemini (short labels to fit on one row).

### 9. Answer feedback
- After a user answers a question, they must be provided with **reasoning (explanation)** and **links to relevant references**.

## Data storage

- Target: **AWS DynamoDB** (NoSQL, on-demand capacity to keep costs low).
- Two tables:
  - `SmartLearningUsers` (partition key `Id`): accounts, profile, selected cert, selected AI provider, per-domain mastery/progress.
  - `SmartLearningQuestions` (partition key `Id`): generated questions + answer history (review/references).
- Falls back to in-memory storage for local development when DynamoDB is not configured.

## GitHub

- Code pushed to https://github.com/yuningpu/smartlearning (master branch).
- `appsettings.json` (real API keys) is **gitignored** and NOT in the repo — contributors must supply their own keys via `appsettings.example.json` or user-secrets.