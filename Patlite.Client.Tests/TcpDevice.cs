namespace Patlite.Client;

using System.Net;
using System.Net.Sockets;

internal sealed class TcpDevice : IDisposable
{
    private readonly TcpListener listener;

    private Socket? connection;

    public IPAddress Address => ((IPEndPoint)listener.LocalEndpoint).Address;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public TcpDevice(IPAddress? address = null)
    {
        listener = new TcpListener(address ?? IPAddress.Loopback, 0);
        listener.Start();
    }

    public void Dispose()
    {
        connection?.Dispose();
        listener.Dispose();
    }

    public async ValueTask ConnectAsync(TcpPatliteClient client)
    {
        await client.ConnectAsync(Address, Port, TestContext.Current.CancellationToken);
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

    public void Disconnect() => connection!.Dispose();
}
