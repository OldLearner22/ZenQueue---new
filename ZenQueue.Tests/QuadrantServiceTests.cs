using System;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ZenQueue.Infrastructure.Data;
using ZenQueue.Infrastructure.Services;
using ZenQueue.Shared.Domain;

namespace ZenQueue.Tests
{
    public class QuadrantServiceTests
    {
        private ZenQueueDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ZenQueueDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ZenQueueDbContext(options);
        }

        [Theory]
        [InlineData(true, true, Quadrant.DoNow)]
        [InlineData(false, true, Quadrant.Schedule)]
        [InlineData(true, false, Quadrant.Delegate)]
        [InlineData(false, false, Quadrant.Eliminate)]
        public void ComputeQuadrant_ReturnsExpected(bool urgent, bool important, Quadrant expected)
        {
            using var db = CreateInMemoryContext();
            var svc = new QuadrantService(db);

            var q = svc.ComputeQuadrant(urgent, important);

            Assert.Equal(expected, q);
        }
    }
}
