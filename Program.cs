using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using MPC_DiscordBot;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        //DiscordSocketConfigの設定
        var discordConfig = new DiscordSocketConfig()
        {
            GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildMessages,
            LogLevel = LogSeverity.Debug
        };

        builder.Services.AddSingleton(discordConfig);
        builder.Services.AddSingleton<DiscordSocketClient>();
        builder.Services.AddSingleton<InteractionService>(services =>
            new InteractionService(services.GetRequiredService<DiscordSocketClient>().Rest));
        builder.Services.AddSingleton<InteractionHandler>();
        builder.Services.AddHostedService<Worker>();

        var host = builder.Build();
        await host.RunAsync();
    }
}
