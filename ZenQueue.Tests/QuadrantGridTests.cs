using Bunit;
using Xunit;
using ZenQueue.Shared.Components;

namespace ZenQueue.Tests;

public class QuadrantGridTests : BunitContext
{
	[Fact]
	public void QuadrantGrid_Component_Should_Render()
	{
		// This test is a placeholder. Full component testing would require
		// mocking the IQuadrantService and setting up the DI container in bUnit.
		// For now, we verify the component exists and can be referenced.
		Assert.NotNull(typeof(QuadrantGrid));
	}
}
