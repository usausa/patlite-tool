namespace Patlite.Client;

using System.Text;

public sealed class TcpPatliteClientTests
{
    private static readonly byte[] Ack = "ACK"u8.ToArray();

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
}
