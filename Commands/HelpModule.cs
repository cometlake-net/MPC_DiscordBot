using Discord;
using Discord.Interactions;

namespace MPC_DiscordBot.Commands;

public sealed class HelpModule(InteractionService interactions)
    : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("help", "スラッシュコマンドの一覧を表示します", runMode: RunMode.Async)]
    public async Task HelpAsync()
    {
        // 説明を二重管理しないよう、起動時に読み込んだコマンド定義をそのまま使う。
        // 実行者のロールによる絞り込みは行わず、各コマンドの実行時チェックに任せる。
        var commandLines = interactions.SlashCommands
            .OrderBy(command => command.Name, StringComparer.Ordinal)
            .Select(command => $"`/{command.Name}` — {command.Description}");
        var message = "**スラッシュコマンド一覧**\n" + string.Join("\n", commandLines);

        // チャンネルには公開せず、実行者だけに見える初回応答を返す。
        await RespondAsync(message, ephemeral: true, allowedMentions: AllowedMentions.None);
    }
}
