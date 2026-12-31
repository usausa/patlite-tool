// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
namespace Patlite.Tools;

using System;

using Smart.CommandLine.Hosting;

public static class CommandBuilderExtensions
{
    public static void AddCommands(this ICommandBuilder commands)
    {
        commands.AddCommand<ClearCommand>();
        commands.AddCommand<WriteCommand>();
        commands.AddCommand<ReadCommand>();
    }
}

public abstract class CommandBase
{
    [Option<string>("--host", "-h", Description = "Host", Required = true)]
    public string Host { get; set; } = default!;

    [Option<int>("--port", "-p", Description = "Port", DefaultValue = 10000)]
    public int Port { get; set; }

    [Option<bool>("--udp", "-u", Description = "Use UDP")]
    public bool Udp { get; set; }

    [Option<int>("--timeout", "-t", Description = "Timeout")]
    public int Timeout { get; set; }

    protected IPatliteClient CreateClient()
    {
        var client = (IPatliteClient)(Udp ? new UdpPatliteClient() : new TcpPatliteClient());
        if (Timeout > 0)
        {
            client.Timeout = TimeSpan.FromMilliseconds(Timeout);
        }
        return client;
    }

    protected static IPAddress ResolveHost(string host) =>
        IPAddress.TryParse(host, out var address)
            ? address
            : Dns.GetHostAddresses(host).OrderBy(static x => x.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).FirstOrDefault()
                ?? throw new InvalidOperationException($"Host has no address. host=[{host}]");

    protected static void WriteResult(CommandContext context, bool result)
    {
        Console.WriteLine(result ? "OK" : "NG");
        if (!result)
        {
            context.ExitCode = 1;
        }
    }
}

// Clear
[Command("clear", "Clear")]
public sealed class ClearCommand : CommandBase, ICommandHandler
{
    public async ValueTask ExecuteAsync(CommandContext context)
    {
        using var client = CreateClient();
        await client.ConnectAsync(ResolveHost(Host), Port);

        var result = await client.WriteAsync(new PatliteStatus());
        WriteResult(context, result);
    }
}

// Write
[Command("write", "Write")]
public sealed class WriteCommand : CommandBase, ICommandHandler
{
    [Option<string>("--color", "-c", Description = "Color", DefaultValue = "")]
    public string Color { get; set; } = default!;

    [Option<bool>("--blink", "-b", Description = "Blink")]
    public bool Blink { get; set; }

    [Option<int>("--buzzer", "-z", Description = "Buzzer")]
    public int Buzzer { get; set; }

    [Option<int>("--wait", "-w", Description = "Wait")]
    public int Wait { get; set; }

    public async ValueTask ExecuteAsync(CommandContext context)
    {
        var status = new PatliteStatus();
        if (Blink)
        {
            status.GreenBlink = Color.Contains('g', StringComparison.OrdinalIgnoreCase);
            status.YellowBlink = Color.Contains('y', StringComparison.OrdinalIgnoreCase);
            status.RedBlink = Color.Contains('r', StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            status.Green = Color.Contains('g', StringComparison.OrdinalIgnoreCase);
            status.Yellow = Color.Contains('y', StringComparison.OrdinalIgnoreCase);
            status.Red = Color.Contains('r', StringComparison.OrdinalIgnoreCase);
        }
        status.Buzzer = Buzzer;

        using var client = CreateClient();
        await client.ConnectAsync(ResolveHost(Host), Port);

        var result = await client.WriteAsync(status);
        WriteResult(context, result);

        if (Wait > 0)
        {
            await Task.Delay(Wait);
            await client.WriteAsync(new PatliteStatus());
        }
    }
}

// Read
[Command("read", "Read")]
public sealed class ReadCommand : CommandBase, ICommandHandler
{
    public async ValueTask ExecuteAsync(CommandContext context)
    {
        using var client = CreateClient();
        await client.ConnectAsync(ResolveHost(Host), Port);

        var status = new PatliteStatus();
        var result = await client.ReadAsync(status);

        WriteResult(context, result);
        if (result)
        {
            if (status.GreenBlink)
            {
                Console.WriteLine("Green: Blink");
            }
            if (status.Green)
            {
                Console.WriteLine("Green: On");
            }
            if (status.YellowBlink)
            {
                Console.WriteLine("Yellow: Blink");
            }
            if (status.Yellow)
            {
                Console.WriteLine("Yellow: On");
            }
            if (status.RedBlink)
            {
                Console.WriteLine("Red: Blink");
            }
            if (status.Red)
            {
                Console.WriteLine("Red: On");
            }
            Console.WriteLine($"Buzzer: {status.Buzzer}");
        }
    }
}
