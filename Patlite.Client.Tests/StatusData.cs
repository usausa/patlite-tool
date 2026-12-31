namespace Patlite.Client;

internal static class StatusData
{
    public static TheoryData<byte> Values =>
    [
        0b00000000,
        0b10000000,
        0b01000000,
        0b00100000,
        0b00010000,
        0b00001000,
        0b00011000,
        0b00000100,
        0b00000010,
        0b00000001,
        0b01010101,
        0b11111111
    ];

    public static PatliteStatus Create(byte value) => new()
    {
        GreenBlink = (value & 0x80) != 0,
        YellowBlink = (value & 0x40) != 0,
        RedBlink = (value & 0x20) != 0,
        Buzzer = (value >> 3) & 0x03,
        Green = (value & 0x04) != 0,
        Yellow = (value & 0x02) != 0,
        Red = (value & 0x01) != 0
    };
}
