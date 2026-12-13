# FinBridge Phase 9 — AI Assistant

## Install
1. Stop the application, save all files and commit Phase 8. Ensure the SQLite database and secrets are not staged.
2. Extract this archive into the FinBridge project root. It adds Services/AiAssistantService.cs, Controllers/AiAssistantController.cs and wwwroot/js/ai-assistant.js. It replaces Views/Support/Details.cshtml and Views/Home/Dashboard.cshtml, based on the Phase 8 package. Compare if you customized those views.
3. In Program.cs, immediately after `builder.Services.AddControllersWithViews();` and before `var app = builder.Build();`, add:

```csharp
builder.Services.AddHttpClient<FinBridge.Services.AiAssistantService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});
```

Do not change the existing authentication, routing, database or seeding configuration.

4. In GroqCloud (https://console.groq.com/), use the free plan, create an API key and confirm `openai/gpt-oss-20b` is accessible. Do not upgrade billing. In PowerShell from the project root (User Secrets were initialized in Phase 2):

```powershell
$key = Read-Host "Paste Groq API key" -AsSecureString
dotnet user-secrets set "Groq:ApiKey" ([System.Net.NetworkCredential]::new("", $key).Password)
Remove-Variable key
```

The key is stored outside the repository; User Secrets are not encrypted. Do not print or share the key or commit it. Production configuration uses `Groq__ApiKey` as an environment variable. No new NuGet packages or database migrations are needed.

5. File > Save All, then `dotnet build`, `dotnet run --launch-profile https`. Log in as Agent and open an existing OPEN ticket (or create one as Customer). Confirm fictional data and analyze. Review the results and copy the suggested draft into the reply composer; only Send response posts it.

## Checks
- All 4 output fields generated dynamically for a new ticket; check sentiment against latest customer message.
- Linked status agrees with actual application status. No linked application means no invented status.
- Try positive, neutral, negative and adversarial ticket text; inspect facts and action relevance manually.
- Agent can edit suggestion; customer sees only the final sent reply. No AI result is saved automatically.
- Customer and Admin cannot call POST /AiAssistant/Analyze; missing CSRF token or synthetic-data confirmation is rejected; resolved tickets cannot be analyzed.
- Missing key, invalid key, timeout or rate limit should show a safe error. Manual replies still work. To test missing key, stop app, remove the secret (`dotnet user-secrets remove "Groq:ApiKey"`), restart and analyze; then reconfigure using the secure prompt above.
- Existing profile, applications, KYC and notifications remain unchanged. Phase 8 pagination fix is preserved because Index.cshtml is not replaced.

## Design / limitations
One server-side HTTPS request to Groq per analysis. Fixed model `openai/gpt-oss-20b`, strict JSON schema plus local validation; next-action codes mapped to fixed labels. The first message, latest customer message and up to five recent messages are included, with per-message length limits. No raw KYC files, profile objects, email addresses or database IDs sent intentionally. Known profile values and common identifier/credential patterns are redacted on a best-effort basis; redaction cannot guarantee anonymization. Use synthetic tickets only, and explicit agent confirmation is required. The model has no tools or permission to change application status or send replies. Output validation checks structure and permitted actions, not factual correctness; agent review remains essential. Results are transient and not written to a database. A single-process concurrency gate and eight-second cooldown reduce accidental repeated calls, but are not distributed rate limiting or a guaranteed daily/token quota. Free provider limits and availability may vary. No live inference or .NET compilation performed in the packaging environment.
