using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class CommandRateLimiterTests
    {
        [Test]
        public void LimiterRejectsCommandsOverConfiguredWindowLimit()
        {
            var limiter = new CommandRateLimiter(2, TimeSpan.FromSeconds(1));

            Assert.That(limiter.TryConsume(TowerId.North, TimeSpan.Zero), Is.True);
            Assert.That(limiter.TryConsume(TowerId.North, TimeSpan.FromMilliseconds(100)), Is.True);
            Assert.That(limiter.TryConsume(TowerId.North, TimeSpan.FromMilliseconds(200)), Is.False);
            Assert.That(limiter.TryConsume(TowerId.North, TimeSpan.FromSeconds(1)), Is.True);
        }

        [Test]
        public void LimiterKeepsTowersIndependent()
        {
            var limiter = new CommandRateLimiter(1, TimeSpan.FromSeconds(1));

            Assert.That(limiter.TryConsume(TowerId.North, TimeSpan.Zero), Is.True);
            Assert.That(limiter.TryConsume(TowerId.South, TimeSpan.Zero), Is.True);
        }
    }
}
