using Discord.Interactions;

namespace MPC_DiscordBot.Commands;

public sealed class MembershipModule : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("join", "入部手続きを開始します")]
    public Task JoinAsync() =>
        RespondAsync("このコマンドはまだ実装されていません。", ephemeral: true);

    [SlashCommand("graduate", "卒業手続きを開始します")]
    public Task GraduateAsync() =>
        RespondAsync("このコマンドはまだ実装されていません。", ephemeral: true);
}
