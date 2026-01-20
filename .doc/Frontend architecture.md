# ZenQueue – Frontend Architecture

## 1. Overview

ZenQueue's frontend is a **Blazor-based**, triage-first interface built around the **Eisenhower matrix**. The UI is implemented as shared Razor components that run in:

- **.NET MAUI Blazor Hybrid** (desktop shell)
- **Blazor Web** (browser shell)

The frontend emphasizes:

- Triage-first workflow (no traditional inbox)
- Quadrant-based layout (Do First, Schedule, Delegate, Eliminate)
- Optional local LLM assistance (Ollama)
- Calm, pastel, Zen-inspired visual language

---

## 2. Tech Stack

- **Framework:** .NET 8+ with Blazor
- **Hosting models:**
  - Blazor Hybrid (.NET MAUI) for desktop
  - Blazor WebAssembly or Server for web
- **UI library:** MudBlazor (or similar) for modern, card-based UI
- **Language:** C# for components and logic, Razor for markup
- **Styling:** CSS (or SCSS) with component-level isolation and a shared theme

Blazor layouts are used to define shared chrome (top navigation, sidebar, etc.) and avoid duplication across pages.

---

## 3. Layout and Navigation

### 3.1 Main Layout

**Component:** `MainLayout.razor`

**Responsibilities:**

- Render global chrome:
  - `TopNavTabs` (Triage, Quadrants, Today, Waiting On, Snoozed, Archive, Settings)
  - Optional sidebar (if needed later)
- Provide a `@Body` region for routed pages

**Structure:**

```razor
<MainLayout>
  <TopNavTabs />
  <div class="main-content">
    @Body
  </div>
</MainLayout>
```

### 3.2 Top Navigation Tabs

**Component:** `TopNavTabs.razor`

**Tabs:**

| Tab | Route |
|-----|-------|
| Triage | `/triage` |
| Quadrants | `/quadrants` |
| Today | `/today` |
| Waiting On | `/waiting` |
| Snoozed | `/snoozed` |
| Archive | `/archive` |
| Settings | `/settings` |

Uses `NavLink` for active state highlighting.

---

## 4. Pages and Component Structure

Follow Blazor guidelines for naming and folder structure: pages in `Pages/`, components in `Components/`, PascalCase names, and `*Page.razor` suffix for routable components.

### 4.1 Pages

**Folder:** `ZenQueue.Shared/Pages`

| Page | Route |
|------|-------|
| `TriagePage.razor` | `/triage` |
| `QuadrantsPage.razor` | `/quadrants` |
| `TodayPage.razor` | `/today` |
| `WaitingOnPage.razor` | `/waiting` |
| `SnoozedPage.razor` | `/snoozed` |
| `ArchivePage.razor` | `/archive` |
| `SettingsPage.razor` | `/settings` |

Each page injects required services (e.g., `ITriageService`, `IQuadrantService`), loads data in `OnInitializedAsync` or `OnParametersSetAsync`, and delegates UI rendering to child components.

### 4.2 Core Components

**Folder:** `ZenQueue.Shared/Components`

**Triage:**

- `TriageList.razor` – Displays list of untriaged items
- `TriageListItem.razor` – Sender, subject, preview, received date
- `TriageDetailPanel.razor` – Composed of:
  - `EmailHeader`
  - `EmailBody`
  - `QuadrantControls`
  - `TaskMetadata`
  - `LLMAssistPanel`

**Quadrants:**

- `QuadrantGrid.razor` – 2×2 grid layout
- `QuadrantCell.razor` – Header (Do First, Schedule, Delegate, Eliminate) with scrollable list of `TaskCard` components
- `TaskCard.razor` – Compact representation of a task/email

**Today:**

- `TodayDoNowList.razor`
- `TodayScheduledList.razor`

**Shared:**

- `TopNavTabs.razor`
- `SearchBar.razor`
- `ToggleSwitch.razor`
- `DatePicker.razor` (or wrapper around library component)
- `Modal.razor`
- `ToastNotifications.razor`
- `LoadingIndicator.razor` – Skeleton loader for async operations
- `ErrorBoundary.razor` – Graceful error display with retry option
- `EmptyState.razor` – Contextual messaging when lists are empty

---

## 5. State Management and Data Flow

### 5.1 Principles

Keep components presentational where possible; push business logic into services. Use dependency injection for services (e.g., `IQuadrantService`, `ITriageService`). Avoid global mutable state; prefer scoped services and explicit data flows.

### 5.2 Typical Flows

**TriagePage:**

1. On load, call `ITriageService.GetPendingTriageAsync`
2. Bind result to `TriageList`
3. When an item is selected, load Email + TaskMeta and pass to `TriageDetailPanel`
4. On save, call `IQuadrantService.UpsertTaskMetaAsync`, then `ITriageService.MarkTriagedAsync`
5. Refresh list

**QuadrantsPage:**

1. On load, call `IQuadrantService.GetByQuadrantAsync` for each quadrant
2. Render `QuadrantGrid` with four `QuadrantCell` components
3. Support drag-and-drop or action buttons to move tasks between quadrants (see Section 8)

**TodayPage:**

1. On load, call `IQuadrantService.GetTodayAsync`
2. Split into Q1 (Do Now) and Q2 (Scheduled) lists

### 5.3 State Synchronisation Across Shells

When running Blazor Server vs WASM vs MAUI Hybrid, persistence contexts differ. To keep state consistent when a user has multiple clients open:

**Recommended approach:** Implement a lightweight event bus using SignalR for real-time sync.

```csharp
public interface ISyncHub
{
    Task TaskMetaChanged(string taskId, TaskMeta updated);
    Task TaskMoved(string taskId, Quadrant from, Quadrant to);
    Task TriageCompleted(string emailId);
}
```

**Client behaviour:**

- On receiving `TaskMetaChanged`, update local cache and re-render affected components
- Use optimistic UI updates with rollback on conflict
- For MAUI Hybrid, maintain a local SQLite cache that syncs when connectivity is restored

**Conflict resolution:** Last-write-wins with timestamp comparison. Surface conflicts to the user only when semantic differences exist (e.g., same task moved to different quadrants by different clients).

---

## 6. LLM Integration

### 6.1 Service Contract

```csharp
public interface ILLMService
{
    /// <summary>
    /// Suggests a quadrant classification for the given email.
    /// Returns a streaming response for progressive UI updates.
    /// </summary>
    IAsyncEnumerable<LLMChunk> SuggestQuadrantAsync(
        Email email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a brief summary of the email content.
    /// </summary>
    IAsyncEnumerable<LLMChunk> SummariseAsync(
        Email email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts actionable tasks from the email body.
    /// </summary>
    IAsyncEnumerable<LLMChunk> ExtractTasksAsync(
        Email email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the local LLM (Ollama) is available.
    /// </summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}

public record LLMChunk(string Text, bool IsComplete, float? Confidence = null);
```

### 6.2 Implementation Notes

**Ollama integration:** Connect via HTTP to `http://localhost:11434/api/generate`. Use `IAsyncEnumerable` for streaming responses so the UI can display partial results.

**Timeout and cancellation:** Set a 30-second timeout for inference. Wire the `CancellationToken` to UI disposal so navigation away cancels pending requests.

**Fallback behaviour:** If `IsAvailableAsync` returns false, hide the `LLMAssistPanel` gracefully. Never block triage on LLM availability.

**Privacy:** All inference runs locally via Ollama. No email content leaves the device unless explicitly configured otherwise.

### 6.3 LLMAssistPanel Component

```razor
@inject ILLMService LLMService

<div class="llm-assist-panel @(IsLoading ? "loading" : "")">
    @if (!IsAvailable)
    {
        <p class="muted">Local AI assistant unavailable</p>
    }
    else if (IsLoading)
    {
        <LoadingIndicator Text="Analysing..." />
        <button @onclick="Cancel">Cancel</button>
    }
    else
    {
        <button @onclick="SuggestQuadrant">Suggest Quadrant</button>
        <button @onclick="Summarise">Summarise</button>
        <button @onclick="ExtractTasks">Extract Tasks</button>
        
        @if (Suggestion != null)
        {
            <div class="suggestion">@Suggestion</div>
        }
    }
</div>
```

---

## 7. Offline-First Support (MAUI Hybrid)

### 7.1 Local Storage Architecture

For the desktop shell, implement offline-first to handle intermittent connectivity:

```
┌─────────────────────────────────────────────────┐
│                   UI Layer                       │
├─────────────────────────────────────────────────┤
│              Service Layer                       │
│   (ITriageService, IQuadrantService, etc.)      │
├─────────────────────────────────────────────────┤
│           Repository Layer                       │
│   ┌─────────────┐    ┌─────────────────────┐   │
│   │ Remote API  │◄──►│ Local SQLite Cache  │   │
│   └─────────────┘    └─────────────────────┘   │
│            ▲                    ▲                │
│            └────────┬───────────┘                │
│                     │                            │
│           ┌─────────▼─────────┐                 │
│           │   Sync Manager    │                 │
│           └───────────────────┘                 │
└─────────────────────────────────────────────────┘
```

### 7.2 Sync Manager Responsibilities

- **Outbound queue:** Triage decisions made offline are queued with timestamps and synced when connectivity resumes
- **Conflict detection:** Compare server state on reconnect; surface conflicts for user resolution
- **Connectivity monitoring:** Use `IConnectivity` (MAUI) to detect network state changes
- **Retry policy:** Exponential backoff with jitter for failed sync attempts

### 7.3 Data Priority

| Data Type | Sync Priority | Offline Behaviour |
|-----------|---------------|-------------------|
| Pending triage items | High | Read from cache; fetch delta on reconnect |
| Quadrant assignments | High | Queue changes; sync immediately when online |
| Email bodies | Medium | Cache recent; fetch on demand |
| Archive | Low | Paginate from server; minimal local cache |

---

## 8. Drag-and-Drop Implementation

Blazor's native drag-and-drop is limited. Use MudBlazor's `MudDropZone` for cross-quadrant task movement.

### 8.1 Component Structure

```razor
<MudDropContainer T="TaskCard" Items="@AllTasks" ItemsSelector="@((item, zone) => item.Quadrant == zone)">
    <ChildContent>
        <div class="quadrant-grid">
            <MudDropZone T="TaskCard" Identifier="@Quadrant.DoFirst" Class="quadrant-cell q1">
                <MudText Typo="Typo.h6">Do First</MudText>
            </MudDropZone>
            <MudDropZone T="TaskCard" Identifier="@Quadrant.Schedule" Class="quadrant-cell q2">
                <MudText Typo="Typo.h6">Schedule</MudText>
            </MudDropZone>
            <!-- Q3 and Q4 zones -->
        </div>
    </ChildContent>
    <ItemRenderer>
        <TaskCard Task="@context" />
    </ItemRenderer>
</MudDropContainer>
```

### 8.2 Drop Handler

```csharp
private async Task OnItemDropped(MudItemDropInfo<TaskCard> dropInfo)
{
    var task = dropInfo.Item;
    var newQuadrant = Enum.Parse<Quadrant>(dropInfo.DropzoneIdentifier);
    
    if (task.Quadrant == newQuadrant) return;
    
    var previousQuadrant = task.Quadrant;
    task.Quadrant = newQuadrant; // Optimistic update
    
    try
    {
        await QuadrantService.MoveTaskAsync(task.Id, newQuadrant);
    }
    catch
    {
        task.Quadrant = previousQuadrant; // Rollback
        ToastService.ShowError("Failed to move task. Please try again.");
    }
}
```

### 8.3 Accessibility

Provide keyboard-accessible action buttons as an alternative to drag-and-drop. Each `TaskCard` includes a "Move to..." dropdown for users who cannot use drag interactions.

---

## 9. Error Handling and Loading States

### 9.1 Shared Patterns

All async operations follow a consistent pattern for loading, error, and empty states.

**Loading state:**

```razor
@if (IsLoading)
{
    <LoadingIndicator />
}
else if (HasError)
{
    <ErrorDisplay Message="@ErrorMessage" OnRetry="LoadDataAsync" />
}
else if (Items.Count == 0)
{
    <EmptyState Icon="inbox" Message="No items to triage" />
}
else
{
    <TriageList Items="@Items" />
}
```

### 9.2 LoadingIndicator Component

Use skeleton loaders that match the shape of the content being loaded:

```razor
<div class="skeleton-list">
    @for (int i = 0; i < 5; i++)
    {
        <div class="skeleton-item">
            <div class="skeleton-avatar"></div>
            <div class="skeleton-lines">
                <div class="skeleton-line short"></div>
                <div class="skeleton-line long"></div>
            </div>
        </div>
    }
</div>
```

### 9.3 ErrorBoundary Component

Wrap pages in an error boundary to catch unhandled exceptions:

```razor
<ErrorBoundary @ref="errorBoundary">
    <ChildContent>
        @Body
    </ChildContent>
    <ErrorContent Context="exception">
        <ErrorDisplay 
            Message="Something went wrong" 
            Details="@exception.Message"
            OnRetry="() => errorBoundary.Recover()" />
    </ErrorContent>
</ErrorBoundary>
```

### 9.4 Toast Notifications

Use `ToastNotifications.razor` for transient feedback:

| Scenario | Toast Type | Duration |
|----------|------------|----------|
| Task moved successfully | Success | 3s |
| Offline action queued | Info | 4s |
| Sync conflict detected | Warning | 6s |
| API error | Error | 8s (dismissible) |

---

## 10. Styling and Theming

### 10.1 Design Language

| Property | Value |
|----------|-------|
| Style | Soft, Zen-inspired, minimal |
| Background | `#F9FAFB` |
| Text | `#111827` |
| Accent (primary) | Pastel teal |

**Quadrant accents:**

| Quadrant | Colour | Hex |
|----------|--------|-----|
| Q1 (Do First) | Soft coral | `#FED7D7` |
| Q2 (Schedule) | Soft teal | `#C6F6D5` |
| Q3 (Delegate) | Soft blue | `#BEE3F8` |
| Q4 (Eliminate) | Muted gray | `#E2E8F0` |

### 10.2 Implementation

Use Blazor CSS isolation (`*.razor.css`) for component-specific styles. Define a shared theme file (e.g., `Theme.css` or MudBlazor theme configuration). Use layout components to centralise shared UI (top nav, etc.).

---

## 11. Performance Best Practices

- Keep components small and focused; avoid "god components"
- Use `@key` in lists to improve rendering stability
- Avoid heavy logic in `OnAfterRenderAsync`; prefer `OnInitializedAsync`
- Use `Virtualize` for long lists (triage queue, archive)
- Minimise JS interop; rely on Blazor components where possible
- Reuse layout and shared components to reduce duplication and maintenance cost
- Debounce search input to avoid excessive API calls
- Cache LLM suggestions per email ID to avoid redundant inference

---

## 12. Testing Strategy

### 12.1 Component Testing

Use bUnit for Blazor component tests:

```csharp
[Fact]
public void TriageList_ShowsEmptyState_WhenNoItems()
{
    var ctx = new TestContext();
    var cut = ctx.RenderComponent<TriageList>(parameters => 
        parameters.Add(p => p.Items, new List<TriageItem>()));
    
    cut.Find(".empty-state").TextContent.Should().Contain("No items");
}
```

### 12.2 Service Mocking

Mock services for isolated component tests:

```csharp
var mockTriageService = new Mock<ITriageService>();
mockTriageService
    .Setup(s => s.GetPendingTriageAsync(It.IsAny<CancellationToken>()))
    .ReturnsAsync(new List<TriageItem> { testItem });

services.AddSingleton(mockTriageService.Object);
```

### 12.3 Integration Testing

Test full user flows with Playwright or Selenium for critical paths: completing triage, moving tasks between quadrants, and offline sync behaviour.