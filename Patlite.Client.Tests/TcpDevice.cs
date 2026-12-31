namespace Patlite.Client;

using System.Net;
using System.Net.Sockets;

internal sealed class TcpDevice : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    private Socket? connection;

    public TcpDevice()
    {
        listener.Start();
    }

    public void Dispose()
    {
        connection?.Dispose();
        listener.Dispose();
    }

    public async ValueTask ConnectAsync(TcpPatliteClient client)
    {
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, TestContext.Current.CancellationToken);
        connection = await listener.AcceptSocketAsync(TestContext.Current.CancellationToken);
        connection.NoDelay = true;
    }

    public async ValueTask<byte[]> ReceiveAsync(int length)
    {
        var buffer = new byte[length];
        await using var stream = new NetworkStream(connection!);
        await stream.ReadExactlyAsync(buffer, TestContext.Current.CancellationToken);
        return buffer;
    }

    public async ValueTask SendAsync(params byte[] data) =>
        await connection!.SendAsync(data, TestContext.Current.CancellationToken);
}
