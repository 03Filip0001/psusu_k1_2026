using Kolokvijum1; // ✅ ovo mora biti tu
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace TestProject2
{
    public class UnitTest1
    {
        [Fact]
        public void Job_ValidPayload_CreatesSuccessfully()
        {
            var job = new Job(Guid.NewGuid(), JobType.PRIME, "numbers:100", 1);
            Assert.NotNull(job);
        }

        [Fact]
        public void Job_EmptyPayload_ThrowsException()
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                new Job(Guid.NewGuid(), JobType.PRIME, "", 1));
        }

        [Fact]
        public void Job_WhitespacePayload_ThrowsException()
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                new Job(Guid.NewGuid(), JobType.PRIME, "   ", 1));
        }

        [Fact]
        public void Job_PropertiesSetCorrectly()
        {
            var id = Guid.NewGuid();
            var job = new Job(id, JobType.IO, "delay:500", 3);

            Assert.Equal(id, job.Id);
            Assert.Equal(JobType.IO, job.Type);
            Assert.Equal("delay:500", job.Payload);
            Assert.Equal(3, job.Priority);
        }
    }
}
