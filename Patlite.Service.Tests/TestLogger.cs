namespace Patlite.Service;

using Microsoft.Extensions.Logging;

internal sealed class TestLogger : ILogger<PatliteService>
{
    private readonly TaskCompletionSource<Exception> error = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<Exception> Error => error.Task;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if ((logLevel == LogLevel.Error) && (exception is not null))
        {
            error.TrySetResult(exception);
        }
    }
}
