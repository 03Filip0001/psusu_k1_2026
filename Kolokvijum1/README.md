# Industrial Processing System API

Thread-safe industrijski sistem za obradu poslova (Jobs) sa prioritetima.

## Karakteristike

- **Thread-Safe Processing**: Koristi se `ReaderWriterLockSlim` i lock iskazi za sigurnost u multi-threaded okruženju
- **Priority Queue**: Job-evi se procesiraju po prioritetu korišćenjem `SortedSet<T>`
- **Configurable Worker Threads**: Broj worker niti se konfiguriše iz XML fajla
- **Event-Driven Architecture**: `JobCompleted` i `JobFailed` events za praćenje stanja
- **Job Types**: 
  - **PRIME**: CPU-bound zadaci za pronalaženje prostih brojeva
  - **IO**: I/O simulacija sa kašnjenjima
- **Idempotency**: Isti Job (isti ID) se obrađuje samo jednom
- **Retry Mechanism**: Automatski retry sa 2-sekundnim timeout-om (3 pokušaja max)
- **Event Logging**: Svi eventi se logiraju u `JobEvents.log` sa timestamp-ima
- **LINQ Queries**: 
  - `GetTopJobs(int n)`: Vraća top N jobs po prioritetu
  - `GetJob(Guid id)`: Pronalazi job po ID-u
- **Report Generation**: Automatski generiši XML izvještaje na svakom minutu sa:
  - Brojem obrađenih job-eva po tipu
  - Prosečnim vremenom izvršavanja
  - Brojem neuspešnih job-eva
- **Report Rotation**: Čuva se maksimalno 10 izvještaja, zatim se stari prepisu

## Konfiguracija

Fajl: `SystemConfig.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<SystemConfig>
  <WorkerCount>5</WorkerCount>
  <MaxQueueSize>100</MaxQueueSize>
  <Jobs>
    <Job Type="Prime" Payload="numbers:5_000,threads:3" Priority="2"/>
    <Job Type="IO" Payload="delay:500" Priority="1"/>
  </Jobs>
</SystemConfig>
```

### Parametri

- `WorkerCount`: Broj radnih niti (preporučeno 3-8)
- `MaxQueueSize`: Maksimalna dužina reda čekanja
- Job `Type`: PRIME ili IO
- Job `Payload`: 
  - PRIME: `numbers:N,threads:T` (N = broj, T = broj niti)
  - IO: `delay:D` (D = kašnjenje u milliseconds)
- Job `Priority`: Veće vrednosti = veći prioritet

## Klase

### Job
```csharp
public class Job {
    public Guid Id { get; }
    public JobType Type { get; }
    public string Payload { get; }
    public int Priority { get; }
}
```

### JobHandle
```csharp
public class JobHandle {
    public Guid Id { get; }
    public Task<int> Result { get; }
}
```

### ProcessingSystem
```csharp
public class ProcessingSystem {
    public ProcessingSystem(int workerCount, int maxQueueSize)
    public JobHandle Submit(Job job)
    public IEnumerable<Job> GetTopJobs(int n)
    public Job GetJob(Guid id)
    public void GenerateReport()
    public void Shutdown()
    
    public event EventHandler<JobEventArgs> JobCompleted
    public event EventHandler<JobEventArgs> JobFailed
}
```

## Korišćenje

```csharp
// Inicijalizacija
ProcessingSystem system = new ProcessingSystem(5, 100);

// Pretplata na događaje
system.JobCompleted += (s, e) => 
    Console.WriteLine($"Završen: {e.JobId}, Rezultat: {e.Result}");

system.JobFailed += (s, e) => 
    Console.WriteLine($"Neuspešan: {e.JobId}");

// Submission job-a
Job job = new Job(Guid.NewGuid(), JobType.PRIME, "numbers:10_000,threads:2", 1);
JobHandle handle = system.Submit(job);

// Čekanje rezultata
int result = await handle.Result;

// Gatuljenje sistema
system.Shutdown();
```

## Fajlovi

### JobEvents.log
Format: `[DateTime] [Status] JobId, Result`

Primer:
```
[2026-05-06 08:37:33.725] [COMPLETED] 9bc64bff-74ea-4c66-a04b-fcb938297345, 1229
[2026-05-06 08:35:33.409] [ABORT] 83a72022-f3ec-4a6a-9ed4-b1b367c3a737, -1
```

### Reports/Report_*.xml
XML izvještaj sa statistikom obrađenih job-eva:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Report GeneratedAt="2026-05-06T08:37:33.735...">
  <JobType Type="PRIME" ExecutedCount="3" AverageExecutionTimeMs="8.31" FailureCount="0" />
  <JobType Type="IO" ExecutedCount="4" AverageExecutionTimeMs="750.5" FailureCount="0" />
</Report>
```

## Timeout i Retry

- **Timeout**: 2 sekunde po pokušaju
- **Max Retries**: 3 pokušaja
- **Failure Logging**: ABORT status se logira nakon svih neuspešnih pokušaja

Primer: Ako job traje duže od 2 sekunde, sistema će pokušati 3 puta sa 100ms kašnjenja između pokušaja.

## Thread Safety

- Prioritetni red: `SortedSet<Job>` sa lock-om
- Execution history: `Dictionary<Guid, JobExecutionInfo>` sa lock-om  
- Processed jobs tracking: `HashSet<Guid>` sa lock-om
- Worker coordination: `ManualResetEvent` za signaliziranje

## Primena

Odličan za:
- Obradu queueu od poslova sa različitim prioritetima
- Simulaciju real-world job processing sistama
- Demonstraciju thread-safety koncepata
- Obučavanje async/await i TPL (Task Parallel Library)

## Zahtevanja

- .NET Framework 4.7.2+
- System.Xml.Linq za XML obradu
- System.Threading za threading funkcionalnost
