using Xunit;
using Moq;
using ZenQueue.Infrastructure.Services;
using ZenQueue.Shared.Domain;
using ZenQueue.Shared.Services;

namespace ZenQueue.Tests;

public class TriageServiceTests
{
	private readonly Mock<IStorageService> _mockStorage;
	private readonly TriageService _service;

	public TriageServiceTests()
	{
		_mockStorage = new Mock<IStorageService>();
		_service = new TriageService(_mockStorage.Object);
	}

	[Fact]
	public async Task GetPendingTriageAsync_Should_Delegate_To_Storage_Service()
	{
		// Arrange
		var triageItems = new List<TriageItem>
		{
			new TriageItem { Id = Guid.NewGuid(), EmailId = Guid.NewGuid(), IsTriaged = false }
		};
		_mockStorage.Setup(s => s.GetPendingTriageAsync(It.IsAny<CancellationToken>())).ReturnsAsync(triageItems);

		// Act
		var result = await _service.GetPendingTriageAsync(CancellationToken.None);

		// Assert
		Assert.Single(result);
		_mockStorage.Verify(s => s.GetPendingTriageAsync(It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task MarkTriagedAsync_Should_Delegate_To_Storage_Service()
	{
		// Arrange
		var triageItemId = Guid.NewGuid();
		_mockStorage.Setup(s => s.MarkTriagedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

		// Act
		await _service.MarkTriagedAsync(triageItemId, CancellationToken.None);

		// Assert
		_mockStorage.Verify(s => s.MarkTriagedAsync(triageItemId, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task GetPendingTriageAsync_Should_Return_Empty_When_No_Pending_Items()
	{
		// Arrange
		_mockStorage.Setup(s => s.GetPendingTriageAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<TriageItem>());

		// Act
		var result = await _service.GetPendingTriageAsync(CancellationToken.None);

		// Assert
		Assert.Empty(result);
	}
}

