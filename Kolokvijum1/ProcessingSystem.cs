using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Kolokvijum1
{
    // Jednostavni event argumenti
    public class JobEventArgs : EventArgs
    {
        public Guid JobId { get; }
        public int Result { get; }

        public JobEventArgs(Guid jobId, int result)
        {
            JobId = jobId;
            Result = result;
        }
    }

    // Glavna klasa za obradu job-eva
    public class ProcessingSystem
    {
        private int _maxQueueSize { get; }
        private List<Job> _jobQueue = new List<Job>();
        private HashSet<Guid> _processedIds = new HashSet<Guid>();
        private Dictionary<Guid, int> _results = new Dictionary<Guid, int>();
        private object _lock = new object();
        private volatile bool _isRunning = true;
        private Thread[] _workers;

        private int _reportIndex = 0;

        public event EventHandler<JobEventArgs> JobCompleted;
        public event EventHandler<JobEventArgs> JobFailed;

        public ProcessingSystem(int workerCount, int maxQueueSize)
        {
            if (workerCount <= 0)
                throw new ArgumentException("Broj worker niti mora biti > 0");

            if (maxQueueSize <= 0)
                throw new ArgumentException("Broj worker niti mora biti > 0");

            _maxQueueSize = maxQueueSize;

            // Kreiraj worker niti
            _workers = new Thread[workerCount];
            for (int i = 0; i < workerCount; i++)
            {
                _workers[i] = new Thread(WorkerFunction)
                {
                    IsBackground = true,
                    Name = $"Worker-{i}"
                };
                _workers[i].Start();
            }
        }

        public JobHandle Submit(Job job)
        {
            lock (_lock)
            {
                if (_processedIds.Contains(job.Id))
                    throw new InvalidOperationException("Job već postoji.");

                if (_jobQueue.Count >= _maxQueueSize)
                    throw new InvalidOperationException("Queue je pun, job odbijen.");
                
                _processedIds.Add(job.Id);
                _jobQueue.Add(job);
                // Sortiraj po prioritetu (veći = napred)
                _jobQueue = _jobQueue.OrderBy(j => j.Priority).ToList();
                // Console.WriteLine(_jobQueue[0].Priority);
                // _jobQueue = _jobQueue.OrderByDescending(j => j.Priority).ToList();
            }

            // Kreiraj task koji čeka rezultat
            var resultTask = Task.Run(() => WaitForResult(job.Id));
            return new JobHandle(job.Id, resultTask);
        }

        private int WaitForResult(Guid jobId)
        {
            while (true)
            {
                lock (_lock)
                {
                    if (_results.ContainsKey(jobId))
                        return _results[jobId];
                }
                Thread.Sleep(100);
            }
        }

        private void WorkerFunction()
        {
            while (_isRunning)
            {
                Job job = null;

                // Uzmi prvi job iz queue-a
                lock (_lock)
                {
                    if (_jobQueue.Count > 0)
                    {
                        job = _jobQueue[0];
                        _jobQueue.RemoveAt(0);
                    }
                }

                if (job == null)
                {
                    Thread.Sleep(100);
                    continue;
                }

                // Obradi job
                ProcessJob(job);
            }
        }

        private void ProcessJob(Job job)
        {
            int result = -1;
            bool success = false;

            // Pokušaj do 3 puta
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    // Obradi sa timeout-om od 2 sekunde
                    var task = Task.Run(() => ExecuteJob(job));
                    if (task.Wait(TimeSpan.FromSeconds(2)))
                    {
                        result = task.Result;
                        success = true;
                        break;
                    }
                }
                catch { }

                if (!success && attempt < 2)
                    Thread.Sleep(100);
            }

            // Čuva rezultat
            lock (_lock)
            {
                _results[job.Id] = result;
            }

            // Pošalji event i ispis
            if (success)
            {
                Console.WriteLine($"Job završen: {job.Id}, Rezultat: {result}");
                JobCompleted?.Invoke(this, new JobEventArgs(job.Id, result));
            }
            else
            {
                Console.WriteLine($"Job neuspešan: {job.Id}");
                JobFailed?.Invoke(this, new JobEventArgs(job.Id, -1));
            }

            // Logira se
            LogEvent(job.Id, success ? "OK" : "ABORT", result);
        }

        private int ExecuteJob(Job job)
        {
            if (job.Type == JobType.PRIME)
            {
                // Pronađi proste brojeve
                int limit = ExtractNumber(job.Payload, "numbers", 10000);
                int count = 0;

                for (int i = 2; i <= limit; i++)
                {
                    if (IsPrime(i))
                        count++;
                }
                return count;
            }
            else // IO
            {
                // Simulacija I/O sa kašnjenjem
                int delay = ExtractNumber(job.Payload, "delay", 1000);
                Thread.Sleep(delay);
                return new Random().Next(0, 101);
            }
        }

        private bool IsPrime(int number)
        {
            if (number < 2) return false;
            if (number == 2) return true;
            if (number % 2 == 0) return false;

            for (int i = 3; i * i <= number; i += 2)
            {
                if (number % i == 0)
                    return false;
            }
            return true;
        }

        private int ExtractNumber(string payload, string key, int defaultValue)
        {
            try
            {
                var parts = payload.Split(',');
                foreach (var part in parts)
                {
                    if (part.Contains(key + ":"))
                    {
                        var value = part.Split(':')[1].Replace("_", "");
                        return int.Parse(value);
                    }
                }
            }
            catch { }
            return defaultValue;
        }

        private void LogEvent(Guid jobId, string status, int result)
        {
            string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{status}] {jobId}, {result}";

            Task.Run(() => 
            {
                try
                {
                    lock (_lock)
                    {
                        File.AppendAllText("JobEvents.log", entry + Environment.NewLine);
                    }
                }
                catch { }
            });
        }

        public IEnumerable<Job> GetTopJobs(int n)
        {
            lock (_lock)
            {
                return _jobQueue.OrderBy(j => j.Priority).Take(n).ToList();
            }
        }

        public Job GetJob(Guid id)
        {
            lock (_lock)
            {
                return _jobQueue.FirstOrDefault(j => j.Id == id);
            }
        }

        //public void GenerateReport()
        //{
        //    lock (_lock)
        //    {
        //        if (_results.Count == 0)
        //            return;

        //        int successful = _results.Values.Count(r => r > 0);
        //        int failed = _results.Values.Count(r => r < 0);

        //        string report = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] "
        //            + $"Obrađeno: {_results.Count}, Uspešno: {successful}, Neuspešno: {failed}";

        //        try
        //        {
        //            File.AppendAllText("Report.log", report + Environment.NewLine);
        //            Console.WriteLine($"Izvještaj: {report}");
        //        }
        //        catch { }
        //    }
        //}

        public void GenerateReport()
        {
            Dictionary<Guid, int> snapshot;
            lock (_lock)
            {
                if (_results.Count == 0) return;
                snapshot = new Dictionary<Guid, int>(_results);
            }

            // LINQ van locka
            int successful = snapshot.Values.Count(r => r >= 0);
            int failed = snapshot.Values.Count(r => r < 0);

            var xml = new XElement("Report",
                new XAttribute("DateTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                new XElement("Total", snapshot.Count),
                new XElement("Successful", successful),
                new XElement("Failed", failed)
            );

            int index;
            lock (_lock) { index = _reportIndex++ % 10; }

            string filename = $"Report_{index}.xml";

            Task.Run(() => 
            {
                try { xml.Save(filename); }
                catch { }
            });

            Console.WriteLine($"Izvještaj generisan: {filename}");
        }

        public void Shutdown()
        {
            _isRunning = false;
            foreach (var worker in _workers)
            {
                worker.Join(5000);
            }
        }
    }
}

