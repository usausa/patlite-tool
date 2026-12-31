namespace Patlite.Client;

using System.Net;
using System.Net.Sockets;
using System.Text;

public sealed class TcpPatliteClientTests
{
    private static readonly byte[] Ack = "ACK"u8.ToArray();

    private static readonly byte[] Nak = "NAK"u8.ToArray();

    //--------------------------------------------------------------------------------
    // Write
    //--------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(StatusData.Values), MemberType = typeof(StatusData))]
    public async Task StatusIsSent(byte value)
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(StatusData.Create(value), TestContext.Current.CancellationToken);
        var request = await device.ReceiveAsync(2);
        await device.SendAsync(Ack);

        // Assert
        Assert.Equal([(byte)'W', value], request);
        Assert.True(await result);
    }

    [Fact]
    public async Task SplitAcknowledgeIsSuccess()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Ack[..1]);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await device.SendAsync(Ack[1..]);

        // Assert
        Assert.True(await result);
    }

    [Fact]
    public async Task NegativeAcknowledgeIsFailure()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Nak);

        // Assert
        Assert.False(await result);
    }

    [Fact]
    public async Task NegativeAcknowledgeKeepsConnection()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);
        var failed = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Nak);
        Assert.False(await failed);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Ack);

        // Assert
        Assert.True(await result);
    }

    [Theory]
    [InlineData("ACKACK", true)]
    [InlineData("NAK\r\n", false)]
    [InlineData("ERR", false)]
    public async Task UnexpectedWriteResponseClosesConnection(string response, bool expected)
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        client.Timeout = TimeSpan.FromSeconds(1);
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Encoding.ASCII.GetBytes(response));

        // Assert
        Assert.Equal(expected, await result);
        Assert.False(await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<EndOfStreamException>(async () => await device.ReceiveAsync(1));
    }

    [Fact]
    public async Task RestOfResponseIsNotNextResult()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);
        var first = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Ack);
        Assert.True(await first);

        // Act
        await device.SendAsync(Ack);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        var result = await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result);
    }

    //--------------------------------------------------------------------------------
    // Read
    //--------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(StatusData.Values), MemberType = typeof(StatusData))]
    public async Task StatusIsReceived(byte value)
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var status = new PatliteStatus();
        var result = client.ReadAsync(status, TestContext.Current.CancellationToken);
        var request = await device.ReceiveAsync(1);
        await device.SendAsync((byte)'R', value);

        // Assert
        Assert.Equal([(byte)'R'], request);
        Assert.True(await result);
        Assert.Equivalent(StatusData.Create(value), status, true);
    }

    [Fact]
    public async Task SplitStatusIsReceived()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var status = new PatliteStatus();
        var result = client.ReadAsync(status, TestContext.Current.CancellationToken);
        await device.ReceiveAsync(1);
        await device.SendAsync("R"u8.ToArray());
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await device.SendAsync(0x01);

        // Assert
        Assert.True(await result);
        Assert.True(status.Red);
    }

    [Theory]
    [InlineData("R\u0001\u0001", true)]
    [InlineData("NAK", false)]
    public async Task UnexpectedReadResponseClosesConnection(string response, bool expected)
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        client.Timeout = TimeSpan.FromSeconds(1);
        await device.ConnectAsync(client);

        // Act
        var status = new PatliteStatus();
        var result = client.ReadAsync(status, TestContext.Current.CancellationToken);
        await device.ReceiveAsync(1);
        await device.SendAsync(Encoding.ASCII.GetBytes(response));

        // Assert
        Assert.Equal(expected, await result);
        Assert.Equal(expected, status.Red);
        Assert.False(await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<EndOfStreamException>(async () => await device.ReceiveAsync(1));
    }

    //--------------------------------------------------------------------------------
    // Connection
    //--------------------------------------------------------------------------------

    [Fact]
    public async Task Ipv6DeviceIsConnected()
    {
        Assert.SkipUnless(Socket.OSSupportsIPv6, "IPv6 is not available.");

        // Arrange
        using var device = new TcpDevice(IPAddress.IPv6Loopback);
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Ack);

        // Assert
        Assert.True(await result);
    }

    [Fact]
    public async Task ConnectTimeoutIsTimeoutException()
    {
        // Arrange
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        listener.Listen(1);
        var endPoint = (IPEndPoint)listener.LocalEndPoint!;
        using var waiting = new WaitingConnections(endPoint);

        using var client = new TcpPatliteClient();
        client.Timeout = TimeSpan.FromMilliseconds(200);

        // Act & Assert
        await Assert.ThrowsAsync<TimeoutException>(async () => await client.ConnectAsync(endPoint.Address, endPoint.Port, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CanceledConnectIsOperationCanceledException()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await client.ConnectAsync(device.Address, device.Port, cts.Token));
    }

    [Fact]
    public async Task DisconnectIsFailure()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        device.Disconnect();

        // Assert
        Assert.False(await result);
        Assert.False(await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        Assert.False(await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReconnectAfterTimeoutIsPossible()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        client.Timeout = TimeSpan.FromMilliseconds(100);
        await device.ConnectAsync(client);
        Assert.False(await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));

        // Act
        client.Timeout = TimeSpan.FromSeconds(5);
        await device.ConnectAsync(client);
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        await device.SendAsync(Ack);

        // Assert
        Assert.True(await result);
    }

    //--------------------------------------------------------------------------------
    // Usage
    //--------------------------------------------------------------------------------

    [Fact]
    public async Task CanceledRequestIsOperationCanceledException()
    {
        // Arrange
        using var device = new TcpDevice();
        using var client = new TcpPatliteClient();
        using var cts = new CancellationTokenSource();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), cts.Token);
        await device.ReceiveAsync(2);
        await cts.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await result);
    }

    [Fact]
    public async Task RequestBeforeConnectIsInvalidOperation()
    {
        // Arrange
        using var client = new TcpPatliteClient();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RequestAfterDisposeIsObjectDisposed()
    {
        // Arrange
        using var device = new TcpDevice();
        var client = new TcpPatliteClient();
        await device.ConnectAsync(client);
        client.Dispose();

        // Act & Assert
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DisposeDuringRequestIsNotNullReference()
    {
        // Arrange
        using var device = new TcpDevice();
        var client = new TcpPatliteClient();
        await device.ConnectAsync(client);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync(2);
        client.Dispose();

        // Assert
        Assert.False(await result);
    }
}
