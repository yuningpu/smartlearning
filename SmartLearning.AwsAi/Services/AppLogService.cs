using System.Collections.Concurrent;

namespace SmartLearning.AwsAi.Services;

/// <summary>
/// In-memory application log with a fixed-size ring buffer.
/// Key application events (login, registration, onboarding, answers, AI provider switches)
/// are written here so they can be reviewed on the /Logs page.
/// </summary>
public interface IAppLog
{
    /// <summary>All log entries, newest first.</summary>
    IReadOnlyList<LogEntry> Entries { get; }

    void Info(string category, string message, string? detail = null);
    void Warn(string category, string message, string? detail = null);
    void Error(string category, string message, string? detail = null);
}

public record LogEntry(DateTime OccurredAt, string Level, string Category, string Message, string? Detail);

public class AppLogService : IAppLog
{
    private const int MaxEntries = 500;
    private readonly ConcurrentQueue<LogEntry> _queue = new();

    public IReadOnlyList<LogEntry> Entries => _queue.Reverse().ToList();

    public void Info(string category, string message, string? detail = null)
        => Write("INFO", category, message, detail);

    public void Warn(string category, string message, string? detail = null)
        => Write("WARN", category, message, detail);

    public void Error(string category, string message, string? detail = null)
        => Write("ERROR", category, message, detail);

    private void Write(string level, string category, string message, string? detail)
    {
        var entry = new LogEntry(DateTime.UtcNow, level, category, message, detail);
        _queue.Enqueue(entry);
        while (_queue.Count > MaxEntries)
            _queue.TryDequeue(out _);
    }
}
