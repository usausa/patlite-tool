namespace Patlite.Service;

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Service start.")]
    public static partial void InfoServiceStart(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Environment: version=[{version}], runtime=[{runtime}], directory=[{directory}]")]
    public static partial void InfoServiceSettingsEnvironment(this ILogger logger, Version? version, Version runtime, string directory);

    [LoggerMessage(Level = LogLevel.Information, Message = "GCSettings: serverGC=[{isServerGC}], latencyMode=[{latencyMode}], largeObjectHeapCompactionMode=[{largeObjectHeapCompactionMode}]")]
    public static partial void InfoServiceSettingsGC(this ILogger logger, bool isServerGC, GCLatencyMode latencyMode, GCLargeObjectHeapCompactionMode largeObjectHeapCompactionMode);

    [LoggerMessage(Level = LogLevel.Information, Message = "ThreadPool: workerThreads=[{workerThreads}], completionPortThreads=[{completionPortThreads}]")]
    public static partial void InfoServiceSettingsThreadPool(this ILogger logger, int workerThreads, int completionPortThreads);

    // Information

    [LoggerMessage(Level = LogLevel.Information, Message = "Write success. color=[{color}], blink=[{blink}], buzzer=[{buzzer}], wait=[{wait}]")]
    public static partial void InfoWriteSuccess(this ILogger logger, string color, bool blink, int buzzer, int wait);

    // Warning

    [LoggerMessage(Level = LogLevel.Warning, Message = "Write failed. color=[{color}], blink=[{blink}], buzzer=[{buzzer}], wait=[{wait}]")]
    public static partial void WarnWriteFailed(this ILogger logger, string color, bool blink, int buzzer, int wait);

    // Error

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception.")]
    public static partial void ErrorUnhandledException(this ILogger logger, Exception ex);
}
