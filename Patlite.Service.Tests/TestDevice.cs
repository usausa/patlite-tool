namespace Patlite.Service;

using System.Net;
using System.Net.Sockets;

internal sealed class TestDevice : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    private Socket? connection;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public TestDevice()
    {
        listener.Start();
    }

    public void Dispose()
    {
        connection?.Dispose();
        listener.Dispose();
    }

    public async ValueTask AcceptAsync() =>
        connection = await listener.AcceptSocketAsync(TestContext.Current.CancellationToken);

    public async ValueTask<byte[]> ReceiveAsync()
    {
        var buffer = new byte[2];
        await using var stream = new NetworkStream(connection!);
        await stream.ReadExactlyAsync(buffer, TestContext.Current.CancellationToken);
        await stream.WriteAsync("ACK"u8.ToArray(), TestContext.Current.CancellationToken);
        return buffer;
    }
}
