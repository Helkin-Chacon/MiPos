using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace MiPos.Api.Logging;

internal class OperationalLogWriter(IConfiguration configuration, IHostEnvironment environment, ILogger<OperationalLogWriter> logger) : BackgroundService
{
    private const long MaxFileBytes = 20 * 1024 * 1024;
    private const long MaxDirectoryBytes = 1024L * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Channel<OperationalLog> queue = Channel.CreateBounded<OperationalLog>(
        new BoundedChannelOptions(1024) { SingleReader = true });
    private readonly string root = Path.GetFullPath(configuration["OperationalLogs:Directory"] ??
        Path.Combine(Environment.GetFolderPath(OperatingSystem.IsWindows()
            ? Environment.SpecialFolder.CommonApplicationData
            : Environment.SpecialFolder.LocalApplicationData), "MiPos", "Logs"), environment.ContentRootPath);
    private long lastWarning;
    private DateTime nextCleanupUtc;

    internal bool Enabled { get; } = configuration.GetValue("OperationalLogs:Enabled", true);

    internal bool TryWrite(OperationalLog entry)
    {
        if (!Enabled)
        {
            return false;
        }

        if (queue.Writer.TryWrite(entry))
        {
            return true;
        }

        Warn("Operational log queue is unavailable or full.");
        return false;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Enabled)
        {
            return;
        }

        await foreach (var entry in queue.Reader.ReadAllAsync())
        {
            try
            {
                await AppendAsync(entry, stoppingToken);
                if (DateTime.UtcNow >= nextCleanupUtc)
                {
                    nextCleanupUtc = DateTime.UtcNow.AddMinutes(5);
                    CleanUp();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                Warn("Could not persist or clean up operational logs.");
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Writer.TryComplete();
        try
        {
            if (ExecuteTask is { } task)
            {
                await task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            await base.StopAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task AppendAsync(OperationalLog entry, CancellationToken cancellationToken)
    {
        var directory = entry.UserId is { } userId
            ? Path.Combine(root, "users", userId.ToString())
            : Path.Combine(root, "system");
        Directory.CreateDirectory(directory);

        var date = entry.LogDateTime.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(entry, entry.GetType(), JsonOptions);
        var bytes = Encoding.UTF8.GetByteCount(json) + 1;
        var part = 0;
        foreach (var path in Directory.EnumerateFiles(directory, $"{date}_*.jsonl"))
        {
            var suffix = Path.GetFileNameWithoutExtension(path).AsSpan(date.Length + 1);
            if (int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out var existingPart))
            {
                part = Math.Max(part, existingPart);
            }
        }

        var name = part == 0 ? date : FormattableString.Invariant($"{date}_{part:D3}");
        var file = new FileInfo(Path.Combine(directory, $"{name}.jsonl"));
        if (file.Exists && file.Length + bytes > MaxFileBytes)
        {
            file = new FileInfo(Path.Combine(directory, FormattableString.Invariant($"{date}_{part + 1:D3}.jsonl")));
        }

        await File.AppendAllTextAsync(file.FullName, json + "\n", cancellationToken);
    }

    private void CleanUp()
    {
        var files = new List<FileInfo>();
        var system = new DirectoryInfo(Path.Combine(root, "system"));
        if (system.Exists)
        {
            files.AddRange(system.EnumerateFiles("*.jsonl"));
        }

        var users = new DirectoryInfo(Path.Combine(root, "users"));
        if (users.Exists)
        {
            foreach (var directory in users.EnumerateDirectories())
            {
                if (Guid.TryParse(directory.Name, out _))
                {
                    files.AddRange(directory.EnumerateFiles("*.jsonl"));
                }
            }
        }

        var cutoff = DateOnly.FromDateTime(DateTime.Now).AddDays(-13);
        long retainedBytes = 0;
        foreach (var file in files.OrderByDescending(file => file.LastWriteTimeUtc))
        {
            var name = Path.GetFileNameWithoutExtension(file.Name);
            var parts = name.Split('_', 2);
            if (!DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) ||
                (parts.Length == 2 && !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _)))
            {
                continue;
            }

            var size = file.Length;
            if (day < cutoff || retainedBytes + size > MaxDirectoryBytes)
            {
                file.Delete();
                continue;
            }

            retainedBytes += size;
        }
    }

    private void Warn(string message)
    {
        var now = Environment.TickCount64;
        var previous = Interlocked.Read(ref lastWarning);
        if ((previous == 0 || now - previous >= 60_000) &&
            Interlocked.CompareExchange(ref lastWarning, now, previous) == previous)
        {
            logger.LogWarning("{OperationalLogWarning}", message);
        }
    }
}
