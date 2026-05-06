using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kolokvijum1
{
    public enum JobType { PRIME, IO }
    
    public class Job
    {
        public Guid Id { get; }
        public JobType Type { get; }
        public string Payload { get; }
        public int Priority { get; }

        public Job(Guid id, JobType type, string payload, int priority)
        {
            if (string.IsNullOrWhiteSpace(payload))
                throw new ArgumentException("Payload ne može biti prazan.");
            
            Id = id;
            Type = type;
            Payload = payload;
            Priority = priority;
        }
    }
}
