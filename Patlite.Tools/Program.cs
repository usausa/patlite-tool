using System.CommandLine.Help;

using Patlite.Tools;

using Smart.CommandLine.Hosting;

var builder = CommandHost.CreateBuilder(args);
builder.ConfigureCommands(commands =>
{
    commands.ConfigureRootCommand(root =>
    {
        root.WithDescription("PATLITE client");
        root.Configure(static command =>
        {
            var help = command.Options.OfType<HelpOption>().First();
            help.Aliases.Remove("-h");
            help.Aliases.Remove("/h");
        });
    });

    commands.AddGlobalFilter<ExceptionFilter>();
    commands.AddCommands();
});

var host = builder.Build();
return await host.RunAsync();
