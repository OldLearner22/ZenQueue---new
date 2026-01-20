using Bunit;
using Xunit;
using ZenQueue.Shared.Components;

namespace ZenQueue.Tests
{
    public class TopNavTabsTests
    {
        [Fact]
        public void RendersExpectedLinks()
        {
            using var ctx = new BunitContext();
            var cut = ctx.Render<TopNavTabs>();

            // Ensure the main sections exist
            Assert.NotNull(cut.Find("a[href='/triage']"));
            Assert.NotNull(cut.Find("a[href='/quadrants']"));
            Assert.NotNull(cut.Find("a[href='/today']"));
            Assert.NotNull(cut.Find("a[href='/waiting']"));
            Assert.NotNull(cut.Find("a[href='/settings']"));
        }
    }
}
