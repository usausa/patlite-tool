namespace Patlite.Client;

public sealed class PatliteStatusTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(256)]
    public void BuzzerOutOfRangeIsRejected(int value)
    {
        // Arrange
        var status = new PatliteStatus();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => status.Buzzer = value);
    }
}
