using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.HotelScope;

/// <summary><see cref="ILogger{TCategoryName}"/> ghi lại mọi dòng nhật ký (mức, ngoại lệ, thông điệp đã định dạng) để test khẳng định «đã ghi lỗi hạ tầng kèm lỗi gốc».</summary>
/// <typeparam name="T">Kiểu chủ của nhật ký.</typeparam>
public sealed class ListLogger<T> : ILogger<T>
{
    private readonly List<LogEntry> _entries = [];

    /// <summary>Một dòng nhật ký đã ghi.</summary>
    /// <param name="Level">Mức.</param>
    /// <param name="Exception">Ngoại lệ đi kèm (có thể null).</param>
    /// <param name="Message">Thông điệp đã định dạng.</param>
    public sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    /// <summary>Các dòng đã ghi (theo thứ tự).</summary>
    public IReadOnlyList<LogEntry> Entries
    {
        get
        {
            lock (_entries) return _entries.ToList();
        }
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (_entries) _entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
    }
}
