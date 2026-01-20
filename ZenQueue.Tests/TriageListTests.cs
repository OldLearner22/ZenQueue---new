using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;
using ZenQueue.Shared.Components;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Tests;

public class TriageListTests : BunitContext
{
	[Fact]
	public void TriageList_Should_Render_All_Items()
	{
		// Arrange
		var items = new List<TriageItem>
		{
			new TriageItem { Id = Guid.NewGuid(), IsTriaged = false },
			new TriageItem { Id = Guid.NewGuid(), IsTriaged = false },
			new TriageItem { Id = Guid.NewGuid(), IsTriaged = false }
		};

		// Act
		var cut = Render<TriageList>(parameters => parameters
			.Add(p => p.Items, items));

		// Assert
		var listItems = cut.FindAll("li");
		Assert.Equal(3, listItems.Count);
	}

	[Fact]
	public void TriageList_Should_Invoke_OnSelect_Callback()
	{
		// Arrange
		var items = new List<TriageItem>
		{
			new TriageItem { Id = Guid.NewGuid(), IsTriaged = false }
		};
		TriageItem? selectedItem = null;
		var callback = EventCallback.Factory.Create<TriageItem>(this, (TriageItem item) => selectedItem = item);

		// Act
		var cut = Render<TriageList>(parameters => parameters
			.Add(p => p.Items, items)
			.Add(p => p.OnSelect, callback));

		var listItem = cut.Find("li");
		listItem.Click();

		// Assert
		Assert.NotNull(selectedItem);
		Assert.Equal(items[0].Id, selectedItem.Id);
	}

	[Fact]
	public void TriageList_Should_Render_Empty_List_When_No_Items()
	{
		// Arrange
		var items = new List<TriageItem>();

		// Act
		var cut = Render<TriageList>(parameters => parameters
			.Add(p => p.Items, items));

		// Assert
		var listItems = cut.FindAll("li");
		Assert.Empty(listItems);
	}
}
