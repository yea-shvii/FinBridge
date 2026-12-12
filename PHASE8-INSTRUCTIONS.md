# FinBridge Phase 8 — Customer support

Requires working Phase 7. Stop the app, save all files, commit Phase 7 and review git status first. Extract this ZIP into the FinBridge project root (the folder with FinBridge.csproj), merging folders and replacing the three existing files Data/ApplicationDbContext.cs, Views/Shared/_Layout.cshtml and Views/Home/Dashboard.cshtml. Compare first if you have customized those files since Phase 7. No new packages or Program.cs changes are required.

Run in PowerShell, one command at a time; stop if a command fails:

```powershell
dotnet build
dotnet ef migrations add AddSupportTicketsAndMessages
dotnet ef database update
dotnet ef migrations has-pending-model-changes
dotnet run --launch-profile https
```

If the named migration already exists, do not add it again. Review any migration before applying; it should add SupportTickets and TicketMessages, their foreign keys and indexes, without dropping existing banking tables.

## Acceptance tests
- As Customer A, open Help & Support, create a ticket with an application link, and create another without an application link. Verify persistence and initial message.
- As Customer B, verify A's tickets are absent; direct access to /Support/Details/{A's ticket ID} must return 404. A modified application ID belonging to A must be rejected by the Create POST for B. Verify an unauthorized Reply POST is rejected (valid CSRF token, different owner's ticket).
- As Agent, open Ticket Queue, filter open/resolved, inspect the ticket and linked application's current status, send a reply. Agent cannot create customer tickets or access Admin/KYC endpoints.
- As Customer A, verify agent reply is visible and send a follow-up.
- As Agent, resolve the ticket after responding. Verify status and conversation persist. Both roles cannot reply to resolved tickets. Customer cannot invoke Resolve, even directly with a valid anti-forgery token.
- Admin must not access /Support (separate operations role). Anonymous access must require sign-in.
- Check invalid category, missing message, overlong subject/body and cross-customer linked application validation. POST endpoints require anti-forgery tokens. A ticket version concurrency token prevents concurrent replies and resolutions from silently overwriting ticket state.
- Retest existing profile, product, application, admin and notification pages.

AI is intentionally not implemented in this phase; the agent panel is a placeholder until Phase 9. All agents share one queue. No assignment workflow, support attachments, reopen flow, email or real-time notifications. Only synthetic data. This is a demo, not production banking software. Source has been reviewed against the Phase 6/7 archives; compile and runtime tests must be performed locally.
