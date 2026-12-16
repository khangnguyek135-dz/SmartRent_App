using System.Collections.Concurrent;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Hosting;

/// <summary>Ghi log ra %LOCALAPPDATA%\SmartRent\logs\smartrent-yyyyMMdd.log (ghi nền, không chặn UI thread).</summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly BlockingCollection<string> _queue = new(4096);
    private readonly Thread _writer;
    private readonly LogLevel _minimum;

    public FileLoggerProvider(LogLevel minimum = LogLevel.Information)
    {
        _minimum = minimum;
        _writer = new Thread(WriteLoop) { IsBackground = true, Name = "SmartRent.FileLogger" };
        _writer.Start();
    }

    public static string CurrentFile => Path.Combine(AppPaths.LogFolder, $"smartrent-{DateTime.Now:yyyyMMdd}.log");

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    private void Enqueue(string line)
    {
        if (!_queue.IsAddingCompleted) _queue.TryAdd(line);
    }

    private void WriteLoop()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.LogFolder);
            foreach (var line in _queue.GetConsumingEnumerable())
            {
                try
                {
                    File.AppendAllText(CurrentFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch (IOException)
                {
                    // Bỏ qua lỗi ghi log tạm thời.
                }
            }
        }
        catch (Exception)
        {
            // Logger không được làm sập ứng dụng.
        }
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _writer.Join(TimeSpan.FromSeconds(1));
    }

    private sealed class FileLogger(FileLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= owner._minimum && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var shortCategory = category[(category.LastIndexOf('.') + 1)..];
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{logLevel.ToString()[..4].ToUpperInvariant()}] {shortCategory}: {formatter(state, exception)}";
            if (exception is not null) line += Environment.NewLine + exception;
            owner.Enqueue(line);
        }
    }
}
