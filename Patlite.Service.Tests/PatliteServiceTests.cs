namespace Patlite.Service;

using System.Net;
using System.Net.Sockets;

using Microsoft.Extensions.Options;

public sealed class PatliteServiceTests
{
    [Fact]
    public async Task ConnectTimeoutIsLogged()
    {
        // Arrange
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var logger = new TestLogger();
        using var service = new PatliteService(logger, Options.Create(new PatliteSetting
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)socket.LocalEndPoint!).Port,
            Timeout = 100
        }));

        // Act
        service.Write("r", false, 0, 0);

        // Assert
        await logger.Error.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task CancelIsAppliedToDequeuedRequest()
    {
        // Arrange
        using var device = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var service = new PatliteService(new TestLogger(), Options.Create(new PatliteSetting
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)device.Client.LocalEndPoint!).Port,
            Udp = true
        }));

        for (var i = 0; i < 3000; i++)
        {
            // Act
            service.Write("r", false, 0, 60000);
            Thread.SpinWait(i % 400);
            service.Cancel();
            service.Write("g", false, 0, 0);

            // Assert
            await WaitForGreenAsync(device).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        }
    }

    private static async Task WaitForGreenAsync(UdpClient device)
    {
        while (true)
        {
            var result = await device.ReceiveAsync(TestContext.Current.CancellationToken);
            await device.SendAsync("ACK"u8.ToArray(), result.RemoteEndPoint, TestContext.Current.CancellationToken);
            if (result.Buffer[1] == 0b00000100)
            {
                return;
            }
        }
    }
}
