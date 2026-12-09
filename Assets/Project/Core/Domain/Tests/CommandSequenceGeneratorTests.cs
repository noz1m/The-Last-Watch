using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class CommandSequenceGeneratorTests
    {
        [Test]
        public void SequencesAreIndependentPerTower()
        {
            var generator = new CommandSequenceGenerator();

            Assert.That(generator.Next(TowerId.North), Is.EqualTo(1));
            Assert.That(generator.Next(TowerId.North), Is.EqualTo(2));
            Assert.That(generator.Next(TowerId.South), Is.EqualTo(1));
        }
    }
}
