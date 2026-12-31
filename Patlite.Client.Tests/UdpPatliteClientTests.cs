namespace Patlite.Client;

using System.Net;
using System.Net.Sockets;

public sealed class UdpPatliteClientTests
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
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var result = client.WriteAsync(StatusData.Create(value), TestContext.Current.CancellationToken);
        var request = await device.ReceiveAsync();
        await device.SendAsync(Ack);

        // Assert
        Assert.Equal([(byte)'W', value], request);
        Assert.True(await result);
    }

    [Fact]
    public async Task NegativeAcknowledgeIsFailure()
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync();
        await device.SendAsync(Nak);

        // Assert
        Assert.False(await result);
    }

    [Fact]
    public async Task LateAcknowledgeIsNotNextResult()
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        client.Timeout = TimeSpan.FromMilliseconds(100);
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);
        Assert.False(await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await device.ReceiveAsync();
        await device.SendAsync(Ack);
        await Task.Delay(50, TestContext.Current.CancellationToken);

        // Act
        client.Timeout = TimeSpan.FromSeconds(5);
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync();
        await device.SendAsync(Nak);

        // Assert
        Assert.False(await result);
    }

    [Fact]
    public async Task ReadResponseIsNotWriteResult()
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync();
        await device.SendAsync((byte)'R', 0x01);
        await device.SendAsync(Ack);

        // Assert
        Assert.True(await result);
    }

    //--------------------------------------------------------------------------------
    // Read
    //--------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(StatusData.Values), MemberType = typeof(StatusData))]
    public async Task StatusIsReceived(byte value)
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var status = new PatliteStatus();
        var result = client.ReadAsync(status, TestContext.Current.CancellationToken);
        var request = await device.ReceiveAsync();
        await device.SendAsync((byte)'R', value);

        // Assert
        Assert.Equal([(byte)'R'], request);
        Assert.True(await result);
        Assert.Equivalent(StatusData.Create(value), status, true);
    }

    [Fact]
    public async Task WriteResponseIsNotReadResult()
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var status = new PatliteStatus();
        var result = client.ReadAsync(status, TestContext.Current.CancellationToken);
        await device.ReceiveAsync();
        await device.SendAsync(Ack);
        await device.SendAsync((byte)'R', 0x01);

        // Assert
        Assert.True(await result);
        Assert.True(status.Red);
    }

    //--------------------------------------------------------------------------------
    // Usage
    //--------------------------------------------------------------------------------

    [Fact]
    public async Task Ipv6DeviceIsConnected()
    {
        Assert.SkipUnless(Socket.OSSupportsIPv6, "IPv6 is not available.");

        // Arrange
        using var device = new UdpDevice(IPAddress.IPv6Loopback);
        using var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken);
        await device.ReceiveAsync();
        await device.SendAsync(Ack);

        // Assert
        Assert.True(await result);
    }

    [Fact]
    public async Task CanceledRequestIsOperationCanceledException()
    {
        // Arrange
        using var device = new UdpDevice();
        using var client = new UdpPatliteClient();
        using var cts = new CancellationTokenSource();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);

        // Act
        var result = client.WriteAsync(new PatliteStatus(), cts.Token);
        await device.ReceiveAsync();
        await cts.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await result);
    }

    [Fact]
    public async Task RequestBeforeConnectIsInvalidOperation()
    {
        // Arrange
        using var client = new UdpPatliteClient();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RequestAfterDisposeIsObjectDisposed()
    {
        // Arrange
        using var device = new UdpDevice();
        var client = new UdpPatliteClient();
        await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken);
        client.Dispose();

        // Act & Assert
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.ConnectAsync(device.Address, device.Port, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.WriteAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await client.ReadAsync(new PatliteStatus(), TestContext.Current.CancellationToken));
    }
}
