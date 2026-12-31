namespace Patlite.Client;

public sealed class UdpPatliteClientTests
{
    private static readonly byte[] Ack = "ACK"u8.ToArray();

    private static readonly byte[] Nak = "NAK"u8.ToArray();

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
}
