using Microsoft.EntityFrameworkCore;
using Xunit;
using ZenQueue.Infrastructure.Data;
using ZenQueue.Infrastructure.Services;
using ZenQueue.Shared.Domain;
using TaskStatus = ZenQueue.Shared.Domain.TaskStatus;

namespace ZenQueue.Tests;

public class TriageWorkflowIntegrationTests : IAsyncLifetime
{
	private ZenQueueDbContext? _dbContext;
	private EfCoreStorageService? _storageService;
	private QuadrantService? _quadrantService;
	private TriageService? _triageService;

	public async Task InitializeAsync()
	{
		var options = new DbContextOptionsBuilder<ZenQueueDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		_dbContext = new ZenQueueDbContext(options);
		_storageService = new EfCoreStorageService(_dbContext);
		_quadrantService = new QuadrantService(_dbContext);
		_triageService = new TriageService(_storageService);
	}

	public async Task DisposeAsync()
	{
		if (_dbContext != null)
		{
			await _dbContext.DisposeAsync();
		}
	}

	[Fact]
	public async Task Full_Triage_Workflow_Should_Complete_Successfully()
	{
		// Arrange: Create an email
		var email = new Email
		{
			ExternalId = "ext-workflow-test",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Important Task Email",
			BodyPreview = "This task is urgent and important",
			BodyHtml = "<p>This task is urgent and important</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		await _storageService!.AddOrUpdateEmailAsync(email, CancellationToken.None);
		var createdEmail = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-workflow-test");

		// Step 1: Create a triage item (not triaged yet)
		var triageItem = new TriageItem { EmailId = createdEmail.Id, IsTriaged = false };
		await _storageService.AddTriageItemAsync(triageItem, CancellationToken.None);
		var addedTriageItem = await _dbContext.TriageItems.FirstAsync(t => t.EmailId == createdEmail.Id);

		// Step 2: Verify it appears in pending triage
		var pendingTriage = await _storageService.GetNewEmailsAsync(CancellationToken.None);
		Assert.NotEmpty(pendingTriage);
		Assert.True(pendingTriage.Any(e => e.Id == createdEmail.Id), "Email should appear in pending triage");

		// Step 3: Create a task with urgent+important flags (Q1: Do Now)
		var taskMeta = new TaskMeta
		{
			EmailId = createdEmail.Id,
			Urgent = true,
			Important = true,
			Quadrant = Quadrant.DoNow,
			DueAt = DateTimeOffset.UtcNow.AddDays(1),
			Status = TaskStatus.New,
			Notes = "Review and respond immediately"
		};
		var createdTask = await _storageService.UpsertTaskMetaAsync(taskMeta, CancellationToken.None);

		// Step 4: Mark email as triaged
		await _storageService.MarkTriagedAsync(addedTriageItem.Id, CancellationToken.None);

		// Step 5: Verify email no longer appears in pending triage
		var updatedPending = await _storageService.GetNewEmailsAsync(CancellationToken.None);
		Assert.False(updatedPending.Any(e => e.Id == createdEmail.Id), "Triaged email should not appear in pending");

		// Step 6: Verify task appears in Q1 (Do Now)
		var q1Tasks = await _quadrantService!.GetByQuadrantAsync(Quadrant.DoNow, CancellationToken.None);
		Assert.NotEmpty(q1Tasks);
		Assert.True(q1Tasks.Any(t => t.Id == createdTask.Id), "Task should appear in Q1");

		// Step 7: Verify quadrant computation is correct
		var computedQuadrant = _quadrantService.ComputeQuadrant(true, true);
		Assert.Equal(Quadrant.DoNow, computedQuadrant);

		// Step 8: Update task status to Done and verify
		createdTask.Status = TaskStatus.Done;
		await _storageService.UpsertTaskMetaAsync(createdTask, CancellationToken.None);

		var updatedTask = await _dbContext.TaskMetas.FindAsync(createdTask.Id);
		Assert.NotNull(updatedTask);
		Assert.Equal(TaskStatus.Done, updatedTask.Status);
	}

	[Fact]
	public async Task Email_Sync_To_Triage_Workflow_Should_Create_Unread_Items()
	{
		// Simulate receiving multiple emails from sync
		var emails = new List<Email>
		{
			new Email
			{
				ExternalId = "sync-email-1",
				AccountId = "user@example.com",
				Sender = "alice@example.com",
				Recipients = "user@example.com",
				Subject = "Meeting tomorrow",
				BodyPreview = "Let's meet tomorrow",
				BodyHtml = "<p>Let's meet tomorrow</p>",
				ReceivedAt = DateTimeOffset.UtcNow
			},
			new Email
			{
				ExternalId = "sync-email-2",
				AccountId = "user@example.com",
				Sender = "bob@example.com",
				Recipients = "user@example.com",
				Subject = "Code review needed",
				BodyPreview = "Please review PR #42",
				BodyHtml = "<p>Please review PR #42</p>",
				ReceivedAt = DateTimeOffset.UtcNow
			}
		};

		// Store emails and create triage items
		foreach (var emailRecord in emails)
		{
			await _storageService!.AddOrUpdateEmailAsync(emailRecord, CancellationToken.None);
			var createdEmail = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == emailRecord.ExternalId);
			var triageItem = new TriageItem { EmailId = createdEmail.Id, IsTriaged = false };
			await _storageService.AddTriageItemAsync(triageItem, CancellationToken.None);
		}

		// Verify both appear in pending triage
		var pending = await _storageService!.GetNewEmailsAsync(CancellationToken.None);
		Assert.Equal(2, pending.Count);

		// Triage the first email as Q2 (Schedule)
		var firstEmail = pending[0];
		var firstTriage = await _dbContext!.TriageItems.FirstAsync(t => t.EmailId == firstEmail.Id);
		var firstTask = new TaskMeta
		{
			EmailId = firstEmail.Id,
			Urgent = false,
			Important = true,
			Quadrant = Quadrant.Schedule,
			DueAt = DateTimeOffset.UtcNow.AddDays(3),
			Status = TaskStatus.New
		};
		await _storageService.UpsertTaskMetaAsync(firstTask, CancellationToken.None);
		await _storageService.MarkTriagedAsync(firstTriage.Id, CancellationToken.None);

		// Verify only one remains in pending
		var stillPending = await _storageService.GetNewEmailsAsync(CancellationToken.None);
		Assert.Single(stillPending);
		Assert.Equal("sync-email-2", stillPending[0].ExternalId);
	}

	[Fact]
	public async Task Quadrant_Filtering_Should_Return_Correct_Tasks()
	{
		// Create 4 emails with different urgent/important combinations
		var configs = new[]
		{
			(urgent: true, important: true), // Q1
			(urgent: false, important: true), // Q2
			(urgent: true, important: false), // Q3
			(urgent: false, important: false) // Q4
		};

		foreach (var (urgent, important) in configs)
		{
			var email = new Email
			{
				ExternalId = $"quadrant-test-{urgent}-{important}",
				AccountId = "user@example.com",
				Sender = $"sender-{urgent}-{important}@example.com",
				Recipients = "user@example.com",
				Subject = $"Task U={urgent} I={important}",
				BodyPreview = $"Task U={urgent} I={important}",
				BodyHtml = $"<p>Task U={urgent} I={important}</p>",
				ReceivedAt = DateTimeOffset.UtcNow
			};
			await _storageService!.AddOrUpdateEmailAsync(email, CancellationToken.None);
			var createdEmail = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == $"quadrant-test-{urgent}-{important}");

			var quadrant = _quadrantService!.ComputeQuadrant(urgent, important);
			var taskMeta = new TaskMeta
			{
				EmailId = createdEmail.Id,
				Urgent = urgent,
				Important = important,
				Quadrant = quadrant,
				Status = TaskStatus.New
			};
			await _storageService.UpsertTaskMetaAsync(taskMeta, CancellationToken.None);
		}

		// Verify each quadrant has exactly 1 task
		var q1 = await _quadrantService!.GetByQuadrantAsync(Quadrant.DoNow, CancellationToken.None);
		var q2 = await _quadrantService.GetByQuadrantAsync(Quadrant.Schedule, CancellationToken.None);
		var q3 = await _quadrantService.GetByQuadrantAsync(Quadrant.Delegate, CancellationToken.None);
		var q4 = await _quadrantService.GetByQuadrantAsync(Quadrant.Eliminate, CancellationToken.None);

		Assert.Single(q1);
		Assert.Single(q2);
		Assert.Single(q3);
		Assert.Single(q4);
	}
}
