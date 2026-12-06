# CC-APPSDEV22 Final — Sentiment Analysis Dashboard for Feedback Forms

Full-stack capstone: ASP.NET Core Web API + EF Core + JWT + Blazor WASM + free LLM (Groq / Ollama).

Student: **Johnnel Artiaga**, **Ethan Ulbenario**, **Kent Galinato** · Repo target: `CC-APPSDEV22-Final-Artiaga`

## Solution layout

```
SentimentFeedback.sln
src/SentimentFeedbackApi/      # Web API, EF Core, JWT, AI, Dockerfile
src/SentimentDashboardUI/     # Blazor WebAssembly UI
```

## Prerequisites

- .NET 10 SDK
- (Optional) Groq API key **or** local [Ollama](https://ollama.com) with `llama3`

## Setup

```bash
cd "Finals/Week 10"
dotnet restore SentimentFeedback.sln
cd src/SentimentFeedbackApi
dotnet ef database update
```

### Secure Groq key (Final Guide pattern)

```bash
cd src/SentimentFeedbackApi
dotnet user-secrets set "Groq:ApiKey" "gsk_xxxxxxxxxxxx"
dotnet user-secrets set "Groq:Model" "openai/gpt-oss-20b"
```

If Groq is unset, the API falls back to Ollama at `http://localhost:11434`.

## Run (two terminals)

```bash
# Terminal 1 — API (Swagger at /swagger)
cd src/SentimentFeedbackApi
dotnet watch run --launch-profile http

# Terminal 2 — Blazor UI
cd src/SentimentDashboardUI
dotnet watch run --launch-profile http
```

- API: `http://localhost:5257`
- UI: `http://localhost:5160`

## Lab accounts

| Username | Password     | Role  |
|----------|--------------|-------|
| admin    | password123  | Admin |
| user     | password123  | User  |

## Features mapped to Final Guide rubric

1. Web API with related entities `FeedbackForm` 1—* `FeedbackEntry`
2. EF Core Code-First migration + transaction on form create/delete
3. DTOs + AutoMapper + DataAnnotations
4. JWT + Admin/User roles
5. Blazor consumes API via `FeedbackApiClient` (HttpClient)
6. CRUD UI + confirmation modal + toast notifications
7. AI analyze / executive summary (Groq or Ollama), key in user-secrets
8. `src/SentimentFeedbackApi/Dockerfile`
9. GitHub + commit history + tags (`attempt-1`, `attempt-2`)
10. PDF documentation (Attempt 1 / Attempt 2)

## Docker (API)

```bash
cd src/SentimentFeedbackApi
docker build -t sentiment-feedback-api .
docker run --rm -p 8080:8080 sentiment-feedback-api
```

## Team contributors
- yojielethan
- KentGalinato
