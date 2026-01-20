# ZenQueue – Logo concept and architectural document

## 1. Brand and logo concept

### 1.1 Brand essence

- **Name:** ZenQueue  
- **Core themes:** Calm, clarity, flow, intentional decision‑making  
- **Product idea:** Email as a triage queue, not an inbox; decisions via Eisenhower quadrants; optional local LLM assistance.

### 1.2 Logo concept

**Primary idea:** A minimal, calm mark that combines:

- A **queue/flow motif** (ordered items).
- A subtle **four‑quadrant grid** (Eisenhower).
- A sense of **balance/Zen** (rounded corners, soft geometry).

#### 1.2.1 Symbol

- **Base shape:** Rounded square (representing stability and an app “tile”).
- **Inside:**  
  - Four subtle quadrants (thin lines, low contrast).  
  - A **single highlighted “tile”** progressing along a path (queue) that passes through or across the quadrants—suggesting triage and flow.
- **Style:**
  - Flat, minimal, no gradients by default.
  - Optional soft shadow for app icon usage.

#### 1.2.2 Color palette

- **Primary:**  
  - Deep ink: `#111827` (text, primary icon strokes)  
  - Zen teal: `#14B8A6` (accent, active quadrant/queue tile)
- **Secondary:**  
  - Soft gray: `#E5E7EB` (backgrounds, dividers)  
  - Warm off‑white: `#F9FAFB` (panels, cards)
- **Quadrant hints (optional in UI, not necessarily in logo):**
  - Q1 (Do now): `#EF4444` (subtle red accent)
  - Q2 (Schedule): `#22C55E`
  - Q3 (Delegate): `#3B82F6`
  - Q4 (Eliminate): `#6B7280`

#### 1.2.3 Typography

- **Wordmark:**  
  - Sans‑serif, geometric but soft (e.g., similar to Inter, SF Pro, or Poppins).  
  - Lowercase “zenqueue” or “ZenQueue” for a calm but confident feel.
- **Treatment:**  
  - “Zen” in regular weight, “Queue” in medium weight.  
  - Tight but not cramped letter spacing.

#### 1.2.4 Usage

- **App icon:** Symbol only (rounded square with internal grid + queue tile).
- **Website/header:** Symbol + wordmark “ZenQueue”.
- **Monochrome version:** Single‑color ink for dark/light backgrounds.

---

## 2. ZenQueue – Architectural document

### 2.1 Product overview

ZenQueue is a cross‑platform email client that replaces the traditional inbox with a **triage‑first workflow** based on the **Eisenhower matrix**:

- Q1 – Do now (Urgent & Important)  
- Q2 – Schedule (Not urgent & Important)  
- Q3 – Delegate (Urgent & Not important)  
- Q4 – Eliminate (Not urgent & Not important)

There is **no Inbox view**. Instead:

- New/unclassified emails appear in a **Triage** view.
- Once classified, they live in **Quadrant** and **Today** views.
- A **local LLM (Ollama)** can assist with triage (summaries, suggested quadrants, suggested actions).

ZenQueue is implemented as a **Blazor‑based shared UI** hosted in:

- A **.NET MAUI Blazor Hybrid app** for native desktop/mobile.  
- A **Blazor Web app** for browser access, sharing the same Razor components and logic.

---

### 2.2 High‑level architecture

#### 2.2.1 Layers

1. **Presentation layer (Blazor UI)**
   - Razor components for Triage, Quadrants, Today, Waiting On, Settings.
   - Shared between MAUI Hybrid and Web via a Razor Class Library.

2. **Application layer**
   - Orchestrates workflows: triage, classification, quadrant transitions, Today aggregation.
   - Coordinates between UI and domain services.

3. **Domain layer**
   - Core models: `Email`, `TriageItem`, `TaskMeta`, `Quadrant`, `LLMSuggestion`.
   - Business rules: Eisenhower classification, triage state, Today logic.

4. **Infrastructure layer**
   - Email integration (IMAP/SMTP/Graph).
   - Local storage (SQLite / IndexedDB).
   - LLM integration (Ollama via HTTP).
   - Settings, logging, notifications.

#### 2.2.2 Projects (solution structure)

- `ZenQueue.Shared`  
  - Razor components (UI)  
  - Domain models  
  - Application services interfaces and implementations

- `ZenQueue.Maui`  
  - .NET MAUI Blazor Hybrid app shell (desktop/mobile)  
  - Hosts `ZenQueue.Shared` via `BlazorWebView`

- `ZenQueue.Web`  
  - Blazor Web app (WebAssembly or Server)  
  - References `ZenQueue.Shared` for UI and logic

- `ZenQueue.Infrastructure` (optional separate project)  
  - Email, storage, LLM, settings, logging implementations

---

### 2.3 Client architecture (Blazor component tree)

#### 2.3.1 App shell

- `App.razor`
  - Router
  - ErrorBoundary
  - `MainLayout`

- `MainLayout.razor`
  - `TopBar`
  - `Sidebar`
  - `Body` (content placeholder)

#### 2.3.2 Top‑level pages

- `TriagePage` – shows untriaged emails (replaces Inbox).
- `QuadrantsPage` – Eisenhower matrix view.
- `TodayPage` – actionable list for today (Q1 + scheduled Q2).
- `WaitingOnPage` – delegated items tracking.
- `SnoozedPage` – snoozed triage items.
- `SettingsPage` – accounts, LLM, preferences.
- `EmailPage` – standalone detail view (optional).

#### 2.3.3 Core components

**Triage**

- `TriagePage`
  - `TriageList`
    - `TriageListItem` (repeated)
  - `TriageDetailPanel`

- `TriageDetailPanel`
  - `EmailHeader`
  - `EmailBody`
  - `QuadrantControls`
    - `UrgencyToggle`
    - `ImportanceToggle`
    - `QuadrantBadge`
  - `TaskMetadata`
    - `DueDatePicker`
    - `DelegateSelector`
    - `NotesEditor`
  - `LLMAssistPanel`
    - `SummaryView`
    - `SuggestedQuadrantView`
    - `SuggestedActionsView`

**Quadrants**

- `QuadrantsPage`
  - `QuadrantGrid`
    - `QuadrantCell` (x4)
      - `QuadrantHeader`
      - `EmailCard` (repeated)
  - `DragDropLayer` (drag between quadrants)

**Today**

- `TodayPage`
  - `TodayDoNowList` (Q1 due today/overdue)
  - `TodayScheduledList` (Q2 scheduled for today)

**Shared**

- `SearchBar`
- `Badge`
- `ToggleSwitch`
- `Modal`
- `ToastNotifications`
- `LoadingSpinner`

---

### 2.4 Services and domain logic

#### 2.4.1 Service interfaces (DI)

- `IEmailService`
  - Connects to IMAP/SMTP/Graph.
  - Fetches new emails, headers, bodies.
  - Sends replies/forwards.

- `ITriageService`
  - Tracks untriaged emails.
  - Exposes triage queue.
  - Marks items as triaged.

- `IQuadrantService`
  - Computes quadrant from `Urgent`/`Important`.
  - Provides filtered views: Q1–Q4, Today, WaitingOn.

- `ILLMAssistService`
  - Connects to local Ollama via HTTP.
  - Sends email content and context.
  - Returns summary, suggested quadrant, suggested actions.

- `IStorageService`
  - Persists:
    - Email metadata (quadrant, due date, delegate, notes).
    - Triage state.
    - LLM suggestions (optional).

- `ISettingsService`
  - Email accounts, sync intervals.
  - LLM endpoint and model.
  - User preferences.

- `INotificationService`
  - Local notifications (desktop/mobile).
  - In‑app toasts.

#### 2.4.2 Domain model (simplified)

- `Email`
  - `Id`, `ExternalId`, `AccountId`
  - `Sender`, `Recipients`
  - `Subject`, `BodyPreview`, `BodyHtml/Text`
  - `ReceivedAt`, `ThreadId`

- `TriageItem`
  - `EmailId`
  - `IsTriaged` (bool)
  - `CreatedAt`

- `TaskMeta`
  - `EmailId`
  - `Urgent` (bool)
  - `Important` (bool)
  - `Quadrant` (enum: Q1/Q2/Q3/Q4)
  - `DueAt` (nullable)
  - `DelegatedTo` (string/contact)
  - `Status` (enum: New, InProgress, WaitingOn, Done)
  - `Notes` (string)

- `LLMSuggestion`
  - `EmailId`
  - `Summary`
  - `SuggestedQuadrant`
  - `SuggestedActionsJson`
  - `ModelName`
  - `CreatedAt`

---

### 2.5 Triage‑first workflow

1. **Email sync**
   - `EmailService` fetches new emails from servers.
   - For each new email, a `TriageItem` is created with `IsTriaged = false`.
   - No Inbox view—only **Triage** shows these.

2. **Triage view**
   - `TriagePage` lists all `TriageItem`s where `IsTriaged = false`.
   - Selecting an item shows `TriageDetailPanel`.

3. **Manual classification**
   - User sets `Urgent`/`Important` via `QuadrantControls`.
   - `QuadrantService` computes `Quadrant`.
   - On save:
     - `TaskMeta` is persisted.
     - `TriageItem.IsTriaged = true`.

4. **LLM‑assisted triage (optional)**
   - User clicks “Ask AI” in `LLMAssistPanel`.
   - `ILLMAssistService` sends email subject/body to Ollama.
   - LLM returns:
     - Summary.
     - Suggested quadrant.
     - Suggested actions (e.g., reply draft, delegate text).
   - User can accept or override suggestions.

5. **Working from quadrants**
   - `QuadrantsPage` shows all classified items by quadrant.
   - Drag‑and‑drop between quadrants updates `TaskMeta`.

6. **Today view**
   - Combines:
     - Q1 items due today or overdue.
     - Q2 items scheduled for today.
   - Provides a single actionable list.

---

### 2.6 LLM (Ollama) integration

#### 2.6.1 Architecture

- Ollama runs locally on the user’s machine.
- ZenQueue connects via HTTP to a configurable endpoint (e.g., `http://localhost:11434`).
- `ILLMAssistService` encapsulates:
  - Health checks.
  - Model selection.
  - Prompt construction.
  - Response parsing.

#### 2.6.2 Typical flow

1. User opens an email in `TriageDetailPanel`.
2. Clicks “AI assist”.
3. `ILLMAssistService` sends:
   - Email subject + body.
   - Optional context (user preferences, previous decisions).
4. LLM responds with structured JSON:
   - `summary`
   - `suggestedQuadrant`
   - `suggestedActions`
5. UI displays suggestions; user can:
   - Apply suggested quadrant.
   - Insert suggested reply.
   - Use suggested delegate text.

#### 2.6.3 Privacy

- All LLM processing is local by default.
- Email content is not sent to external services unless user explicitly configures a remote endpoint.

---

### 2.7 Data storage and sync

#### 2.7.1 Local storage

- **Desktop/Mobile:** SQLite via EF Core.
- **Web:** IndexedDB via `IStorageService` abstraction.

Stored data:

- Email metadata (not necessarily full bodies).
- Triage state.
- Quadrant classification.
- LLM suggestions (optional).

#### 2.7.2 Email server sync

- `EmailService` handles:
  - Initial sync (headers + bodies as needed).
  - Periodic sync (new, updated, deleted).
- Quadrant classification is **local metadata**, not server folders (optionally mapped to labels later).

---

### 2.8 Deployment and configuration

#### 2.8.1 Desktop/mobile (Blazor Hybrid)

- .NET MAUI Blazor Hybrid app packaged per platform (Windows, macOS, etc.).  
- Uses WebView2 on Windows to host Blazor content.

#### 2.8.2 Web

- Blazor Web app (WebAssembly or Server) referencing `ZenQueue.Shared` for UI and logic.

#### 2.8.3 Configuration

- `appsettings.json` / platform‑specific config:
  - Email accounts and providers.
  - LLM endpoint and model.
  - Sync intervals.
  - Logging level.

---

### 2.9 Security and privacy

- Use secure protocols for email (IMAPS, SMTPS, OAuth2 where supported).
- Store credentials using OS‑level secure storage (Keychain, DPAPI, etc.).
- Default to **local‑only LLM**; remote endpoints must be explicitly configured.
- Allow users to:
  - Disable LLM entirely.
  - Restrict which accounts can be used with LLM.
  - Clear stored LLM suggestions.

---
