# ZenQueue – GitHub Copilot implementation guide (end‑to‑end)

Use this as the **single source of truth** for building ZenQueue with GitHub Copilot. It defines the stack, structure, and responsibilities so Copilot can generate consistent, coherent code across the whole app.

## 1. Tech stack and core decisions

**Application type**

- **Primary:** .NET 8+
    
- **UI:** Blazor (Razor components)
    
- **Shells:**
    
    - .NET MAUI Blazor Hybrid app (`ZenQueue.Maui`) for desktop/mobile
        
    - Blazor Web app (`ZenQueue.Web`) for browser
        

**Key libraries**

- Email: `MailKit` (IMAP/SMTP)
    
- Data access: `EF Core` with SQLite (desktop/mobile), abstraction for IndexedDB (web)
    
- DI & config: built‑in ASP.NET Core DI and configuration
    
- HTTP: `HttpClient` for Ollama LLM integration
    

**Core principles**

- No Inbox view—**Triage** is the entry point.
    
- Eisenhower quadrants drive all workflows.
    
- LLM (Ollama) is **optional** and **local‑first**.
    
- Shared logic and UI in a Razor Class Library.
    

## 2. Solution and project structure

Create a solution `ZenQueue.sln` with these projects:

- `ZenQueue.Shared` (Razor Class Library)
    
    - Razor components (UI)
        
    - Domain models
        
    - Service interfaces and core implementations
        
- `ZenQueue.Infrastructure`
    
    - Email, storage, LLM, settings, logging implementations
        
- `ZenQueue.Maui`
    
    - .NET MAUI Blazor Hybrid app shell
        
    - Hosts `ZenQueue.Shared` via `BlazorWebView`
        
- `ZenQueue.Web`
    
    - Blazor WebAssembly or Server app
        
    - References `ZenQueue.Shared` and `ZenQueue.Infrastructure`
        

**Instructions for Copilot**

- When creating new UI components, place them in `ZenQueue.Shared/Components` or `ZenQueue.Shared/Pages`.
    
- When creating services, define interfaces in `ZenQueue.Shared/Services` and implementations in `ZenQueue.Infrastructure/Services`.
    
- Use dependency injection everywhere; no static service locators.
    

## 3. Domain model and core entities

In `ZenQueue.Shared/Domain` define:

- `Email`
    
    - `Guid Id`
        
    - `string ExternalId`
        
    - `string AccountId`
        
    - `string Sender`
        
    - `string Recipients`
        
    - `string Subject`
        
    - `string BodyPreview`
        
    - `string BodyHtml`
        
    - `DateTimeOffset ReceivedAt`
        
    - `string ThreadId`
        
- `TriageItem`
    
    - `Guid Id`
        
    - `Guid EmailId`
        
    - `bool IsTriaged`
        
    - `DateTimeOffset CreatedAt`
        
- `Quadrant` (enum)
    
    - `DoNow` (Q1)
        
    - `Schedule` (Q2)
        
    - `Delegate` (Q3)
        
    - `Eliminate` (Q4)
        
- `TaskStatus` (enum)
    
    - `New`, `InProgress`, `WaitingOn`, `Done`
        
- `TaskMeta`
    
    - `Guid Id`
        
    - `Guid EmailId`
        
    - `bool Urgent`
        
    - `bool Important`
        
    - `Quadrant Quadrant`
        
    - `DateTimeOffset? DueAt`
        
    - `string DelegatedTo`
        
    - `TaskStatus Status`
        
    - `string Notes`
        
- `LLMSuggestion`
    
    - `Guid Id`
        
    - `Guid EmailId`
        
    - `string Summary`
        
    - `Quadrant? SuggestedQuadrant`
        
    - `string SuggestedActionsJson`
        
    - `string ModelName`
        
    - `DateTimeOffset CreatedAt`
        

**Instructions for Copilot**

- Generate EF Core entity configurations for these models.
    
- Ensure navigation properties where needed (e.g., `Email` ↔ `TaskMeta`).
    

## 4. Services and interfaces

In `ZenQueue.Shared/Services` define interfaces:

- `IEmailService`
    
    - `Task SyncAsync(CancellationToken ct)`
        
    - `Task<IReadOnlyList<Email>> GetNewEmailsAsync(CancellationToken ct)`
        
    - `Task SendReplyAsync(Guid emailId, string body, CancellationToken ct)`
        
    - `Task SendForwardAsync(Guid emailId, string to, string body, CancellationToken ct)`
        
- `ITriageService`
    
    - `Task<IReadOnlyList<TriageItem>> GetPendingTriageAsync(CancellationToken ct)`
        
    - `Task MarkTriagedAsync(Guid triageItemId, CancellationToken ct)`
        
- `IQuadrantService`
    
    - `Quadrant ComputeQuadrant(bool urgent, bool important)`
        
    - `Task<TaskMeta> UpsertTaskMetaAsync(TaskMeta meta, CancellationToken ct)`
        
    - `Task<IReadOnlyList<TaskMeta>> GetByQuadrantAsync(Quadrant quadrant, CancellationToken ct)`
        
    - `Task<IReadOnlyList<TaskMeta>> GetTodayAsync(CancellationToken ct)`
        
    - `Task<IReadOnlyList<TaskMeta>> GetWaitingOnAsync(CancellationToken ct)`
        
- `ILLMAssistService`
    
    - `Task<LLMSuggestion?> GetSuggestionAsync(Guid emailId, CancellationToken ct)`
        
    - `Task<bool> IsAvailableAsync(CancellationToken ct)`
        
- `IStorageService`
    
    - CRUD for `Email`, `TriageItem`, `TaskMeta`, `LLMSuggestion`
        
- `ISettingsService`
    
    - Email account configs
        
    - LLM endpoint and model
        
    - Sync intervals
        
- `INotificationService`
    
    - Local notifications
        
    - In‑app toasts
        

In `ZenQueue.Infrastructure/Services` implement:

- `MailKitEmailService : IEmailService`
    
- `EfCoreStorageService : IStorageService`
    
- `QuadrantService : IQuadrantService`
    
- `TriageService : ITriageService`
    
- `OllamaLLMAssistService : ILLMAssistService`
    
- `SettingsService : ISettingsService`
    
- `NotificationService : INotificationService` (stubbed initially)
    

**Instructions for Copilot**

- Use constructor injection for all dependencies.
    
- For `OllamaLLMAssistService`, use `HttpClient` and configurable base URL.
    
- For `QuadrantService`, implement pure logic for quadrant computation and Today/WaitingOn queries.
    

## 5. Data access and EF Core

In `ZenQueue.Infrastructure/Data`:

- Create `ZenQueueDbContext : DbContext` with `DbSet<Email>`, `DbSet<TriageItem>`, `DbSet<TaskMeta>`, `DbSet<LLMSuggestion>`.
    
- Configure SQLite provider for desktop/mobile.
    
- Add migrations and ensure database creation on startup.
    

**Instructions for Copilot**

- Implement `OnModelCreating` with basic constraints and indexes:
    
    - Index on `Email.ExternalId`, `Email.AccountId`, `Email.ReceivedAt`.
        
    - Index on `TriageItem.IsTriaged`.
        
    - Index on `TaskMeta.Quadrant`, `TaskMeta.DueAt`, `TaskMeta.Status`.
        

## 6. LLM (Ollama) integration

In `OllamaLLMAssistService`:

- Use a configurable base URL (e.g., `http://localhost:11434`).
    
- Implement:
    
    - `IsAvailableAsync` by calling a lightweight endpoint or health check.
        
    - `GetSuggestionAsync`:
        
        - Load `Email` from storage.
            
        - Build a prompt including:
            
            - Subject
                
            - Body
                
            - Short explanation of Eisenhower quadrants
                
        - Ask for JSON response:
            
            json
            
            ```
            {
              "summary": "...",
              "suggestedQuadrant": "DoNow|Schedule|Delegate|Eliminate",
              "suggestedActions": [
                { "type": "reply", "text": "..." },
                { "type": "delegate", "text": "..." }
              ]
            }
            ```
            
        - Parse JSON into `LLMSuggestion`.
            

**Instructions for Copilot**

- Always handle HTTP failures gracefully and return `null` suggestions if LLM is unavailable.
    
- Do not block UI; use async/await everywhere.
    

## 7. Blazor UI – pages and components

In `ZenQueue.Shared/Pages`:

- `TriagePage.razor`
    
    - Fetch pending triage items from `ITriageService`.
        
    - Show list using `TriageList` component.
        
    - On selection, show `TriageDetailPanel`.
        
- `QuadrantsPage.razor`
    
    - Fetch tasks grouped by quadrant from `IQuadrantService`.
        
    - Render `QuadrantGrid` with four `QuadrantCell`s.
        
    - Support drag‑and‑drop (start with simple buttons, then enhance).
        
- `TodayPage.razor`
    
    - Fetch Today tasks from `IQuadrantService.GetTodayAsync`.
        
    - Group by Q1/Q2.
        
- `WaitingOnPage.razor`
    
    - Fetch WaitingOn tasks from `IQuadrantService.GetWaitingOnAsync`.
        
- `SnoozedPage.razor`
    
    - Placeholder initially; later integrate snooze metadata.
        
- `SettingsPage.razor`
    
    - Manage email accounts, LLM settings, sync intervals.
        

In `ZenQueue.Shared/Components`:

- `TriageList.razor`
    
- `TriageListItem.razor`
    
- `TriageDetailPanel.razor`
    
    - Shows email header/body.
        
    - `QuadrantControls` (Urgent/Important toggles).
        
    - `TaskMetadata` (due date, delegate, notes).
        
    - `LLMAssistPanel` (summary + suggestions).
        
- `QuadrantGrid.razor`
    
- `QuadrantCell.razor`
    
- `EmailCard.razor`
    
- `TodayDoNowList.razor`
    
- `TodayScheduledList.razor`
    
- Shared UI: `TopBar`, `Sidebar`, `SearchBar`, `ToastNotifications`, etc.
    

**Instructions for Copilot**

- Use `@inject` for services.
    
- Use `OnInitializedAsync` / `OnParametersSetAsync` for data loading.
    
- Keep components focused; push logic into services where possible.
    

## 8. MAUI and Web shells

### `ZenQueue.Maui`

- Create a .NET MAUI app with `MainPage` hosting a `BlazorWebView`.
    
- Register services in `MauiProgram.CreateMauiApp()`:
    
    - `ZenQueueDbContext` with SQLite.
        
    - All service implementations from `ZenQueue.Infrastructure`.
        
- Configure platform‑specific secure storage for credentials (stub initially).
    

### `ZenQueue.Web`

- Create a Blazor WebAssembly or Server app.
    
- Register the same service interfaces.
    
- For storage, either:
    
    - Use server‑side DB (Blazor Server), or
        
    - Implement an `IndexedDbStorageService` for WebAssembly.
        

**Instructions for Copilot**

- Ensure both shells reference `ZenQueue.Shared` and `ZenQueue.Infrastructure`.
    
- Use the same DI registrations where possible via shared extension methods.
    

## 9. Triage workflow implementation

**Flow to implement:**

1. `EmailService.SyncAsync`:
    
    - Fetch new emails from server.
        
    - Store them in DB if not already present.
        
    - Create `TriageItem` for each new email with `IsTriaged = false`.
        
2. `TriagePage`:
    
    - Load pending triage items.
        
    - On selection, load `Email` + `TaskMeta` (if exists).
        
    - Allow user to:
        
        - Set Urgent/Important.
            
        - Edit metadata.
            
        - Save → `QuadrantService.UpsertTaskMetaAsync` + `TriageService.MarkTriagedAsync`.
            
3. `LLMAssistPanel`:
    
    - On “Ask AI”, call `ILLMAssistService.GetSuggestionAsync`.
        
    - Display summary and suggested quadrant/actions.
        
    - Allow user to apply suggested quadrant and/or insert suggested reply text.
        

**Instructions for Copilot**

- Implement this flow end‑to‑end before adding advanced features (drag‑and‑drop, snooze, etc.).
    
- Add basic error handling and loading states.
    

## 10. Testing, CI, and quality

- Add unit tests for:
    
    - `QuadrantService.ComputeQuadrant`
        
    - `QuadrantService.GetTodayAsync` logic
        
    - `OllamaLLMAssistService` JSON parsing (use mocked HTTP responses)
        
- Add integration tests for:
    
    - `EmailService.SyncAsync` with a fake IMAP server (later).
        
- Set up GitHub Actions:
    
    - Build and test on push/PR.
        
    - Linting/formatting (e.g., `dotnet format`).
        

**Instructions for Copilot**

- Generate tests in a `ZenQueue.Tests` project.
    
- Use xUnit or NUnit consistently.
    

## 11. Example prompts to drive Copilot

You can paste these directly in files to steer Copilot:

**Domain models**

> “Create EF Core entities for Email, TriageItem, TaskMeta, LLMSuggestion with appropriate properties and relationships.”

**Quadrant service**

> “Implement IQuadrantService with logic to compute Eisenhower quadrants from urgent/important flags and methods to query Today and WaitingOn tasks using EF Core.”

**LLM service**

> “Implement ILLMAssistService using HttpClient to call a local Ollama endpoint, sending email subject and body and parsing a JSON response into an LLMSuggestion object. Handle failures gracefully.”

**Triage page**

> “Build a Blazor page TriagePage that lists pending triage items, shows a detail panel for the selected email, allows setting urgent/important flags, editing metadata, and saving via IQuadrantService and ITriageService.”