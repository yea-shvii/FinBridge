# FinBridge

**Secure banking onboarding and AI-assisted customer support**

FinBridge is a full-stack web application developed for the Incedo pre-joining assessment. It demonstrates an end-to-end banking application lifecycle, from customer registration and KYC submission to administrator decisions, notifications and AI-assisted support.

The project uses ASP.NET Core MVC and a lightweight relational database, with an AWS-hosted deployment and a context-aware AI assistant. It is designed as a practical, extensible demonstration rather than a production banking system.

> **Demo environment:** FinBridge uses simulated banking products and synthetic customer information. It does not perform real identity verification, lending decisions or financial transactions.

## Features

### Customer portal
- Register, sign in and create or update a personal profile.
- Browse savings accounts, credit cards and personal loans, with product-specific document requirements.
- Submit applications with identity, address and, where applicable, income proof.
- Track the current application status and chronological status history.
- Receive in-app approval or rejection notifications and mark them as read.
- Create support tickets, optionally link an application, and exchange messages with support agents.

### Administrator portal
- View and filter submitted banking applications.
- Review customer profiles and download submitted KYC documents.
- Start application review, approve or reject applications, and record customer-facing decision remarks.
- Maintain an application history with timestamps and the user responsible for each status change.
- Generate customer notifications automatically when a final decision is recorded.

### Support agent portal
- View a shared ticket queue and filter open or resolved tickets.
- Review conversation history and the current status of a linked banking application.
- Analyze tickets using an AI assistant, review and edit suggested replies, send responses, and resolve tickets.
- Continue responding manually if the AI service is unavailable.

## AI assistant

The assistant integrates **GPT-OSS 20B (`openai/gpt-oss-20b`) through GroqCloud** using a server-side HTTP service. One inference request produces four structured outputs:

| Capability | Description |
| --- | --- |
| Ticket summarization | Condenses the reported issue, salient facts and unresolved concerns. |
| Suggested response generation | Drafts a contextual, editable response for the support agent. |
| Sentiment analysis | Classifies customer sentiment as positive, neutral or negative and explains the classification. |
| Next-best actions | Recommends relevant actions from a predefined allowlist. |

Instead of relying only on the customer's description, FinBridge provides the model with selected conversation messages, verified application status and relevant demonstration support rules. This is context-grounded prompting, not a vector-based retrieval-augmented generation (RAG) system.

The backend requests structured JSON, validates the response and maps recommended action codes to fixed labels. The model cannot execute operational actions, approve banking applications or send messages independently.

**Human-in-the-loop workflow:** An agent must explicitly request analysis, review the results, optionally copy and edit the suggested reply, and send it manually.

## Technology stack

| Layer | Technology |
| --- | --- |
| Frontend | Razor Views, Bootstrap 5, HTML, CSS, JavaScript |
| Backend | C#, ASP.NET Core MVC, .NET 10 |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-based and resource-level access checks |
| Database | SQLite |
| Data access | Entity Framework Core and migrations |
| AI integration | GroqCloud API, GPT-OSS 20B |
| Cloud hosting | AWS EC2, Ubuntu 24.04 LTS |
| Web server | Nginx reverse proxy, HTTPS/TLS |
| Process management | systemd |
| Source control | Git and GitHub |

## System architecture

```mermaid
flowchart TD
    C[Customer] --> N[Nginx HTTPS reverse proxy]
    A[Administrator] --> N
    S[Support agent] --> N
    subgraph AWS[AWS EC2 - Ubuntu]
        N --> M[ASP.NET Core MVC / Kestrel]
        M --> I[Identity and authorization]
        M --> B[Banking application and KYC workflows]
        M --> T[Support ticket workflow]
        M --> X[AI Assistant Service]
        I --> E[Entity Framework Core]
        B --> E
        T --> E
        X --> E
        E --> D[(SQLite on persistent EBS storage)]
    end
    X --> G[GroqCloud - GPT-OSS 20B]
    G --> X
```

FinBridge follows a modular monolith approach: the interfaces, controllers, business workflows and data-access layer reside in one deployable MVC application. This reduces deployment complexity while keeping responsibilities separated.

A single EC2 instance and SQLite were selected for the scope, time and cost constraints of the assessment. The architecture avoids the need for a separate managed database, load balancer or object-storage service for this small demonstration.

## Application and support workflows

```mermaid
flowchart LR
    R[Register and complete profile] --> P[Select product]
    P --> K[Upload required KYC]
    K --> S[Submitted]
    S --> U[Under review]
    U --> A[Approved]
    U --> B[Rejected]
    A --> N[Customer notification]
    B --> N
```

## Data model

| Entity | Purpose |
| --- | --- |
| ASP.NET Identity tables | Accounts, password hashes and role assignments |
| CustomerProfile | Customer personal and contact details |
| BankingProduct | Product catalogue and document requirements |
| BankingApplication | Product application, purpose, owner and current status |
| KycDocument | Document metadata and bounded file content |
| ApplicationHistory | Status changes, actor, timestamp and remarks |
| Notification | Customer decision alerts and read status |
| SupportTicket | Issue details, optional application link and ticket status |
| TicketMessage | Persistent customer-agent conversation history |

## Project structure

```text
FinBridge/
├── Areas/Identity/Pages/Account/   # Account registration and Identity UI
├── Controllers/                   # Banking, support and AI endpoints
├── Data/                          # EF Core context, seeding and migrations
├── Models/                        # Database entities and enums
├── Services/                      # AI integration
├── ViewModels/                    # Form inputs and presentation models
├── Views/                         # Razor pages and shared layout
├── wwwroot/                       # CSS, JavaScript and static assets
├── Properties/                    # Local launch settings
├── Program.cs                     # Application startup and configuration
├── appsettings.json                # Non-secret application configuration
└── FinBridge.csproj
```

## Getting started locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git
- A free [GroqCloud](https://console.groq.com/) account and API key for live AI analysis
- Visual Studio or VS Code (optional)

SQLite does not require a separate database server. Clone the repository using its GitHub **Code** button and open a terminal in the directory containing `FinBridge.csproj`.

### 1. Restore dependencies and prepare the database

```powershell
dotnet restore
dotnet build
```

Install the EF Core command-line tool if it is not already installed. Use a version compatible with the project's EF Core 10 dependencies.

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

Apply the existing migrations:

```powershell
dotnet ef database update
```

This creates the SQLite schema and seeds the simulated banking products. Do not create another migration simply to run the existing application.

### 2. Configure local secrets

Use .NET User Secrets in the project directory. If a User Secrets ID has not been initialized, first run `dotnet user-secrets init`.

The following PowerShell commands prompt for values without placing literal secrets in the command history:

```powershell
$admin = Read-Host "Choose a local admin password" -AsSecureString
$agent = Read-Host "Choose a different local agent password" -AsSecureString
$api = Read-Host "Enter your Groq API key" -AsSecureString

dotnet user-secrets set "SeedUsers:AdminPassword" ([System.Net.NetworkCredential]::new("", $admin).Password)
dotnet user-secrets set "SeedUsers:AgentPassword" ([System.Net.NetworkCredential]::new("", $agent).Password)
dotnet user-secrets set "Groq:ApiKey" ([System.Net.NetworkCredential]::new("", $api).Password)

Remove-Variable admin,agent,api
```

Choose strong staff passwords that satisfy Identity's configured password requirements. User Secrets is a development convenience; its local storage is not encrypted. Never commit actual secrets, private keys, database files or uploaded documents to GitHub.

The API key is required for live AI analysis, not for ordinary banking or manual support operations.

### 3. Start the application

```powershell
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

Open the HTTPS address printed in the terminal.

### 4. Access the demonstration roles

| Role | Access method |
| --- | --- |
| Customer | Self-register with a fictional email and password |
| Administrator | `admin@example.com`, using the configured local admin password |
| Support agent | `agent@example.com`, using the configured local agent password |

Staff accounts are provisioned by the application seeder in Development or an explicitly enabled demo environment. Registration always assigns the Customer role. The seeder does not elevate an existing customer account to a privileged role. Changing a seed password after its account already exists does not reset that account's password.

## AWS deployment

FinBridge has been prepared for deployment as a framework-dependent Linux application on AWS EC2. The assessment deployment uses the following layout:

| Component | Configuration |
| --- | --- |
| Application build | `/opt/finbridge` |
| Persistent SQLite database | `/var/lib/finbridge/finbridge.db` |
| Server configuration | `/etc/finbridge.env` (root-restricted permissions) |
| Application service | `finbridge.service` |
| Internal application address | `http://127.0.0.1:5000` |
| External access | Nginx on HTTPS port 443 |

Publish the application and EF Core migration bundle for an x86-64 Linux instance:

```powershell
$out = Join-Path $env:TEMP ("FinBridgeDeploy-" + (Get-Date -Format "yyyyMMddHHmmss"))
dotnet publish -c Release -r linux-x64 --self-contained false -o "$out"
dotnet ef migrations bundle --configuration Release --target-runtime linux-x64 --output "$out\efbundle"
```

The deployment process is:

1. Configure an Ubuntu EC2 instance with a compatible ASP.NET Core runtime and Nginx.
2. Transfer the published build and migration bundle securely over SSH/SCP. Exclude local databases, passwords and API keys.
3. Create a dedicated non-root service account and persistent database directory.
4. Apply the migration bundle to the server database before starting the application.
5. Configure the service with the following environment variables (values supplied privately):

```ini
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000
Demo__Enabled=true
ConnectionStrings__DefaultConnection="Data Source=/var/lib/finbridge/finbridge.db"
Groq__ApiKey="<configured on the server>"
SeedUsers__AdminPassword="<configured on the server>"
SeedUsers__AgentPassword="<configured on the server>"
```

6. Configure systemd to run the application continuously.
7. Configure Nginx as a reverse proxy, forward HTTPS headers correctly, install a trusted certificate, and enable renewal.
8. Restrict SSH and HTTPS access to authorized IP addresses for the assessment; keep the internal application port inaccessible from the internet.

Demo mode permits customer registration without email confirmation for this controlled environment. It must not be used as a substitute for production identity verification. AWS usage and AI quotas are subject to account eligibility and service limits.

## Security and responsible AI

- **Authentication and permissions:** ASP.NET Core Identity manages password hashing and session authentication. Server-side role checks restrict Customer, Admin and Agent operations.
- **Resource ownership:** Customers can access only their own profiles, applications, documents, notifications and tickets.
- **KYC handling:** Uploads are restricted to PDF, JPG/JPEG and PNG files, up to 2 MB each, with extension, MIME and signature checks. Files are stored in the database rather than a public static-file directory. Downloads require authorization.
- **Request integrity:** State-changing forms use anti-forgery validation. Dedicated input models and server-side validation limit overposting.
- **Database consistency:** EF Core transactions and concurrency checks protect key application and ticket state changes.
- **Secret management:** API keys and staff passwords are configured outside the source repository.
- **AI safeguards:** Ticket text is treated as untrusted input. The system applies best-effort redaction, excludes raw KYC files, validates structured responses and limits suggested actions to an allowlist. Agents confirm that the ticket contains synthetic data before invoking the external service.

These controls support a security-conscious assessment demonstration; they do not establish formal security or regulatory compliance.

## Demonstration and verification

The submitted demonstration video walks through customer onboarding, product application, KYC submission, administrative review, notification delivery and the AI-assisted support workflow.

The following scenarios form the functional acceptance checklist:

| Scenario | Expected behavior |
| --- | --- |
| Register and save a profile | Customer account and profile persist |
| Apply for a banking product | Required documents validated; application reference generated |
| Review and decide an application | Valid status transition and history recorded |
| Receive a decision | Customer sees approval or rejection notification |
| Raise and respond to a support ticket | Conversation persists and resolution is enforced |
| Analyze a ticket | All four AI outputs generated for agent review |
| Unauthorized access | Protected endpoints deny access or return not found |
| AI provider unavailable | Manual support replies remain available |

The demo uses fictional customer records. No benchmark accuracy, performance or security audit results are claimed in this README.

**Live demonstration URL and recorded video:** https://drive.google.com/file/d/1RTvHhpIDOw0wIz5p1BVSsvNfJfHDBTGy/view?usp=sharing.

## Scope and future improvements

- SQLite is appropriate for a single-instance demonstration; a production system would require a scalable managed database and private object storage.
- Document signature checks are not malware scanning or genuine identity verification.
- The demo does not provide verified email delivery, staff MFA, real credit assessment or banking transactions.
- AI redaction is best-effort, and structured output validity does not guarantee factual correctness. Only synthetic tickets should be submitted to the external AI API.
- Production readiness would require stronger abuse prevention, operational monitoring, tested backup and recovery, privacy controls and a formal security and compliance review.
- Further improvements include automated regression testing, a measured AI evaluation dataset, CI/CD and more detailed operational analytics.

## Author

**Yashvi Mundra**  
B.Tech. Computer Science and Engineering, Vellore Institute of Technology  
Developed for the Incedo Joiners pre-joining assessment.
