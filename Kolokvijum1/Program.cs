using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.IO;

namespace Kolokvijum1
{
    internal class Program
    {

        static void Main(string[] args)
        {
            List<Thread> submitterThreads = new List<Thread>();

            try
            {
                // Učitaj konfiguraciju iz XML-a
                if (!File.Exists("SystemConfig.xml"))
                {
                    Console.WriteLine("Greška: SystemConfig.xml nije pronađen!");
                    return;
                }

                XDocument config = XDocument.Load("SystemConfig.xml");
                int workerCount = int.Parse(config.Root.Element("WorkerCount")?.Value ?? "5");
                int maxQueueSize = int.Parse(config.Root.Element("MaxQueueSize")?.Value ?? "100");

                Console.WriteLine($"Započinjem sistem sa {workerCount} worker niti...\n");

                // Kreiraj sistem
                ProcessingSystem system = new ProcessingSystem(workerCount, maxQueueSize);

                // Učitaj job iz XML-a
                var jobs = config.Root.Element("Jobs")?.Elements("Job") ?? Enumerable.Empty<XElement>();
                var handles = new List<JobHandle>();

                foreach (var jobElement in jobs)
                {
                    string typeStr = jobElement.Attribute("Type")?.Value ?? "Prime";
                    JobType type = (JobType)Enum.Parse(typeof(JobType), typeStr.ToUpper());
                    string payload = jobElement.Attribute("Payload")?.Value ?? "";
                    int priority = int.Parse(jobElement.Attribute("Priority")?.Value ?? "1");

                    Job job = new Job(Guid.NewGuid(), type, payload, priority);
                    JobHandle handle = system.Submit(job);
                    handles.Add(handle);

                    Console.WriteLine($"Job poslat: {type} (prioritet: {priority})");
                }

                for (int i = 0; i < workerCount; i++)
                {
                    Thread t = new Thread(() =>
                    {
                        var rng = new Random();
                        for (int j = 0; j < 20; j++)
                        {
                            JobType type = rng.Next(2) == 0 ? JobType.PRIME : JobType.IO;
                            int priority = rng.Next(1, 11);
                            var job = new Job(Guid.NewGuid(),
                                type,
                                rng.Next(2) == 0 ? "numbers:5000,threads:4" : "delay:500",
                                priority);
                            try { 
                                handles.Add(system.Submit(job)); 
                                Console.WriteLine($"Job poslat: {type} (prioritet: {priority})");
                            }
                            catch (Exception ex) { 
                                Console.WriteLine("ERROR ADDING JOB: " + ex.Message); 
                            }
                            Thread.Sleep(rng.Next(100, 500));
                        }
                    })
                    { IsBackground = true };

                    submitterThreads.Add(t); 
                    t.Start();
                }

                foreach (var t in submitterThreads)
                    t.Join();

                Console.WriteLine($"\nUkupno job: {handles.Count}\n");

                // Prikaži TOP jobs
                var topJobs = system.GetTopJobs(3);
                if (topJobs.Any())
                {
                    Console.WriteLine("TOP 3 job u queue-u:");
                    foreach (var job in topJobs)
                    {
                        Console.WriteLine($"  - {job.Type} (prioritet: {job.Priority})");
                    }
                    Console.WriteLine();
                }

                // Generiši izvještaj svakog minuta
                Timer timer = new Timer(_ => system.GenerateReport(), null, 
                    TimeSpan.Zero, TimeSpan.FromMinutes(1));

                // Čekaj da se svi job završe
                Console.WriteLine("Obrada job...\n");
                try
                {
                    Task.WaitAll(handles.Select(h => h.Result).ToArray(), TimeSpan.FromSeconds(30));
                    Console.WriteLine("\nSvi job su završeni!");
                }
                catch
                {
                    Console.WriteLine("\nTimeout - neki job nisu završeni.");
                }

                // Zaustavi sistem
                timer.Dispose();
                system.Shutdown();

                Console.WriteLine("\nZavršeno. Pritisnite bilo koju tipku...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Greška: {ex.Message}");
            }
        }
    }
}
