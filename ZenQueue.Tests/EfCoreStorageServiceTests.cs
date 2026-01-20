using Microsoft.EntityFrameworkCore;
using Xunit;
using ZenQueue.Infrastructure.Data;
using ZenQueue.Infrastructure.Services;
using ZenQueue.Shared.Domain;
using TaskStatus = ZenQueue.Shared.Domain.TaskStatus;

namespace ZenQueue.Tests;

public class EfCoreStorageServiceTests : IAsyncLifetime
{
	private ZenQueueDbContext? _dbContext;
	private EfCoreStorageService? _service;

	public async Task InitializeAsync()
	{
		var options = new DbContextOptionsBuilder<ZenQueueDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		_dbContext = new ZenQueueDbContext(options);
		_service = new EfCoreStorageService(_dbContext);
	}

	public async Task DisposeAsync()
	{
		if (_dbContext != null)
		{
			await _dbContext.DisposeAsync();
		}
	}

	[Fact]
	public async Task AddOrUpdateEmailAsync_Should_Add_Email_To_Database()
	{
		// Arrange
		var email = new Email
		{
			ExternalId = "ext-123",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Test Email",
			BodyPreview = "Test preview",
			BodyHtml = "<p>Test</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};

		// Act
		await _service!.AddOrUpdateEmailAsync(email, CancellationToken.None);

		// Assert
		var dbEmail = await _dbContext!.Emails.FirstOrDefaultAsync(e => e.ExternalId == "ext-123");
		Assert.NotNull(dbEmail);
		Assert.Equal("ext-123", dbEmail.ExternalId);
	}

	[Fact]
	public async Task GetEmailAsync_Should_Return_Email()
	{
		// Arrange
		var email = new Email
		{
			ExternalId = "ext-456",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Test",
			BodyPreview = "Test",
			BodyHtml = "<p>Test</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		await _service!.AddOrUpdateEmailAsync(email, CancellationToken.None);
		var stored = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-456");

		// Act
		var result = await _service.GetEmailAsync(stored.Id, CancellationToken.None);

		// Assert
		Assert.NotNull(result);
		Assert.Equal(stored.Id, result.Id);
		Assert.Equal("ext-456", result.ExternalId);
	}

	[Fact]
	public async Task GetNewEmailsAsync_Should_Return_Emails_Without_Triaged_Items()
	{
		// Arrange
		var email1 = new Email
		{
			ExternalId = "ext-1",
			AccountId = "user@example.com",
			Sender = "alice@example.com",
			Recipients = "user@example.com",
			Subject = "New Email",
			BodyPreview = "New",
			BodyHtml = "<p>New</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		var email2 = new Email
		{
			ExternalId = "ext-2",
			AccountId = "user@example.com",
			Sender = "bob@example.com",
			Recipients = "user@example.com",
			Subject = "Already Triaged",
			BodyPreview = "Triaged",
			BodyHtml = "<p>Triaged</p>",
			ReceivedAt = DateTimeOffset.UtcNow.AddHours(-1)
		};

		await _service!.AddOrUpdateEmailAsync(email1, CancellationToken.None);
		await _service.AddOrUpdateEmailAsync(email2, CancellationToken.None);

		var created2 = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-2");

		// Create triaged item for email2
		var triageItem = new TriageItem { EmailId = created2.Id, IsTriaged = true };
		await _service.AddTriageItemAsync(triageItem, CancellationToken.None);

		// Act
		var result = await _service.GetNewEmailsAsync(CancellationToken.None);

		// Assert
		Assert.Single(result);
		Assert.Equal("ext-1", result[0].ExternalId);
	}

	[Fact]
	public async Task UpsertTaskMetaAsync_Should_Add_Or_Update_TaskMeta()
	{
		// Arrange
		var email = new Email
		{
			ExternalId = "ext-789",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Test",
			BodyPreview = "Test",
			BodyHtml = "<p>Test</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		await _service!.AddOrUpdateEmailAsync(email, CancellationToken.None);
		var stored = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-789");

		var taskMeta = new TaskMeta
		{
			EmailId = stored.Id,
			Urgent = true,
			Important = true,
			Quadrant = Quadrant.DoNow,
			Status = TaskStatus.New
		};

		// Act
		var result = await _service.UpsertTaskMetaAsync(taskMeta, CancellationToken.None);

		// Assert
		Assert.NotEqual(Guid.Empty, result.Id);
		Assert.Equal(Quadrant.DoNow, result.Quadrant);
	}

	[Fact]
	public async Task MarkTriagedAsync_Should_Set_IsTriaged_To_True()
	{
		// Arrange
		var email = new Email
		{
			ExternalId = "ext-101",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Test",
			BodyPreview = "Test",
			BodyHtml = "<p>Test</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		await _service!.AddOrUpdateEmailAsync(email, CancellationToken.None);
		var stored = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-101");

		var triageItem = new TriageItem { EmailId = stored.Id, IsTriaged = false };
		await _service.AddTriageItemAsync(triageItem, CancellationToken.None);
		var addedItem = await _dbContext.TriageItems.FirstAsync(t => t.EmailId == stored.Id);

		// Act
		await _service.MarkTriagedAsync(addedItem.Id, CancellationToken.None);

		// Assert
		var updated = await _dbContext.TriageItems.FindAsync(addedItem.Id);
		Assert.NotNull(updated);
		Assert.True(updated.IsTriaged);
	}

	[Fact]
	public async Task UpsertTaskMetaAsync_Should_Update_Task_Properties()
	{
		// Arrange
		var email = new Email
		{
			ExternalId = "ext-202",
			AccountId = "user@example.com",
			Sender = "sender@example.com",
			Recipients = "user@example.com",
			Subject = "Test",
			BodyPreview = "Test",
			BodyHtml = "<p>Test</p>",
			ReceivedAt = DateTimeOffset.UtcNow
		};
		await _service!.AddOrUpdateEmailAsync(email, CancellationToken.None);
		var stored = await _dbContext!.Emails.FirstAsync(e => e.ExternalId == "ext-202");

		var taskMeta = new TaskMeta
		{
			EmailId = stored.Id,
			Urgent = false,
			Important = false,
			Quadrant = Quadrant.Eliminate,
			Status = TaskStatus.New
		};
		var created = await _service.UpsertTaskMetaAsync(taskMeta, CancellationToken.None);

		// Act
		created.Urgent = true;
		created.Important = true;
		created.Quadrant = Quadrant.DoNow;
		created.Status = TaskStatus.InProgress;
		await _service.UpsertTaskMetaAsync(created, CancellationToken.None);

		// Assert
		var updated = await _dbContext.TaskMetas.FindAsync(created.Id);
		Assert.NotNull(updated);
		Assert.True(updated.Urgent);
		Assert.True(updated.Important);
		Assert.Equal(Quadrant.DoNow, updated.Quadrant);
		Assert.Equal(TaskStatus.InProgress, updated.Status);
	}
}
