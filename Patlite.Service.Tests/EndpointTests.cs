namespace Patlite.Service;

using System.Net;
using System.Net.Http.Json;

public sealed class EndpointTests
{
    [Fact]
    public async Task ColorAndBuzzerAreWritten()
    {
        // Arrange
        using var device = new TestDevice();
        await using var application = new PatliteApplication(device.Port);
        using var client = application.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync("/write", new { Color = "gr", Buzzer = 1 }, TestContext.Current.CancellationToken);
        await device.AcceptAsync();
        var request = await device.ReceiveAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("W\x0D"u8, request);
    }

    [Fact]
    public async Task CancelTurnsOffLight()
    {
        // Arrange
        using var device = new TestDevice();
        await using var application = new PatliteApplication(device.Port);
        using var client = application.CreateClient();

        // Act
        using var write = await client.PostAsJsonAsync("/write", new { Color = "r", Blink = true, Wait = 60000 }, TestContext.Current.CancellationToken);
        await device.AcceptAsync();
        var on = await device.ReceiveAsync();
        using var cancel = await client.PostAsync(new Uri("/cancel", UriKind.Relative), null, TestContext.Current.CancellationToken);
        var off = await device.ReceiveAsync();

        // Assert
        Assert.Equal("W\x20"u8, on);
        Assert.Equal("W\0"u8, off);
    }

    [Fact]
    public async Task RequestWithoutColorIsBadRequest()
    {
        // Arrange
        using var device = new TestDevice();
        await using var application = new PatliteApplication(device.Port);
        using var client = application.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync("/write", new { Blink = true }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public async Task BuzzerOutOfRangeIsBadRequest(int buzzer)
    {
        // Arrange
        using var device = new TestDevice();
        await using var application = new PatliteApplication(device.Port);
        using var client = application.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync("/write", new { Color = "r", Buzzer = buzzer }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
