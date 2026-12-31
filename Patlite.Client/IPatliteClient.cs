namespace Patlite.Client;

public interface IPatliteClient : IDisposable
{
    TimeSpan Timeout { get; set; }

    ValueTask ConnectAsync(IPAddress address, int port, CancellationToken cancel = default);

    ValueTask<bool> WriteAsync(PatliteStatus status, CancellationToken cancel = default);

    ValueTask<bool> ReadAsync(PatliteStatus status, CancellationToken cancel = default);
}
