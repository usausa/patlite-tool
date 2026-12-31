namespace Patlite.Client;

public sealed class PatliteStatus
{
    private const int MaxBuzzer = 3;

    public bool GreenBlink { get; set; }

    public bool YellowBlink { get; set; }

    public bool RedBlink { get; set; }

    public int Buzzer
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxBuzzer);
            field = value;
        }
    }

    public bool Green { get; set; }

    public bool Yellow { get; set; }

    public bool Red { get; set; }
}
