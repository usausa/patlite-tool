namespace Patlite.Client;

using System.Net;
using System.Net.Sockets;

internal sealed class UdpDevice : IDisposable
{
    private readonly UdpClient socket = new(new IPEndPoint(IPAddress.Loopback, 0));

    private IPEndPoint? remote;

    public IPAddress Address => ((IPEndPoint)socket.Client.LocalEndPoint!).Address;

    public int Port => ((IPEndPoint)socket.Client.LocalEndPoint!).Port;

    public void Dispose() => socket.Dispose();

    public async ValueTask<byte[]> ReceiveAsync()
    {
        var result = await socket.ReceiveAsync(TestContext.Current.CancellationToken);
        remote = result.RemoteEndPoint;
        return result.Buffer;
    }

    public async ValueTask SendAsync(params byte[] data) =>
        await socket.SendAsync(data, remote, TestContext.Current.CancellationToken);
}
