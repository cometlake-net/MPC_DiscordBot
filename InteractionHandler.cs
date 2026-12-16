using Discord.Interactions;
using Discord.WebSocket;
using MPC_DiscordBot.Commands;

namespace MPC_DiscordBot;

public sealed class InteractionHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<InteractionHandler> logger)
{
    private bool registered;

    public async Task InitializeAsync()
    {
        // 同じアセンブリ内のモジュールをまとめて読み込むため、追加時に個別登録は不要。
        await interactions.AddModulesAsync(typeof(MembershipModule).Assembly, services);
        client.Ready += RegisterCommandsAsync;
        client.InteractionCreated += ExecuteInteractionAsync;
    }

    public void Detach()
    {
        client.Ready -= RegisterCommandsAsync;
        client.InteractionCreated -= ExecuteInteractionAsync;
    }

    private async Task RegisterCommandsAsync()
    {
        // 再接続でも Ready は発火しうる。登録済みなら同じ API 呼び出しを繰り返さない。
        if (registered)
            return;

        // テスト用ギルドを優先する。グローバル登録は明示的に有効化された場合に限る。
        // deleteMissing: false は、今回のモジュールに含まれない既存コマンドを残すため。
        var guildId = configuration.GetValue<ulong?>("Discord:CommandGuildId");
        if (guildId is > 0)
        {
            await interactions.RegisterCommandsToGuildAsync(guildId.Value, deleteMissing: false);
        }
        else if (guildId is null && configuration.GetValue<bool>("Discord:RegisterGlobalCommands"))
        {
            await interactions.RegisterCommandsGloballyAsync(deleteMissing: false);
        }
        else
        {
            logger.LogWarning("No valid command registration target was configured.");
            return;
        }

        registered = true;
    }

    private async Task ExecuteInteractionAsync(SocketInteraction interaction)
    {
        var context = new SocketInteractionContext(client, interaction);
        var result = await interactions.ExecuteCommandAsync(context, services);

        if (!result.IsSuccess)
            logger.LogWarning("Interaction {InteractionId} failed: {ErrorReason}", interaction.Id, result.ErrorReason);
    }
}
