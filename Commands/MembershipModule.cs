using Discord;
using Discord.Net;
using Discord.Interactions;
using Discord.WebSocket;

namespace MPC_DiscordBot.Commands;

public sealed class MembershipModule(IConfiguration configuration, ILogger<MembershipModule> logger)
    : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("join", "入部手続きを開始します", runMode: RunMode.Async)]
    public async Task JoinAsync()
    {
        if (Context.Guild is not { } guild || Context.User is not SocketGuildUser member)
        {
            await RespondAsync("このコマンドはサーバー内で実行してください。", ephemeral: true);
            return;
        }

        var settings = configuration.GetSection("Commands:Join");
        if (!ulong.TryParse(settings["MemberRoleId"], out var roleId) ||
            guild.GetRole(roleId) is not { IsEveryone: false, IsManaged: false } role)
        {
            await RespondAsync("部員ロールが正しく設定されていません。管理者に連絡してください。", ephemeral: true);
            return;
        }

        if (member.Roles.Any(memberRole => memberRole.Id == roleId))
        {
            await RespondAsync("すでに入部済みです", ephemeral: true);
            return;
        }

        if (!ulong.TryParse(settings["RulesChannelId"], out var rulesChannelId) ||
            guild.GetTextChannel(rulesChannelId) is null)
        {
            await RespondAsync("ルールチャンネルが正しく設定されていません。管理者に連絡してください。", ephemeral: true);
            return;
        }

        await DeferAsync(ephemeral: true);
        try
        {
            await member.AddRoleAsync(role);
        }
        catch (HttpException exception)
        {
            logger.LogWarning(exception, "/join could not add role {RoleId} to user {UserId} in guild {GuildId}",
                roleId, member.Id, guild.Id);
            await ModifyOriginalResponseAsync(message =>
                message.Content = "部員ロールを付与できませんでした。管理者に連絡してください。");
            return;
        }

        // 先に非公開の遅延応答を確定し、後続の歓迎メッセージを公開できるようにする。
        await ModifyOriginalResponseAsync(message => message.Content = "部員ロールを付与しました。");
        await FollowupAsync(
            $"{member.Mention}さん、MPCへようこそ！\nサーバーの利用権限を付与しました。\nまず初めに\" <#{rulesChannelId}> \"を確認してね！",
            ephemeral: false,
            allowedMentions: new AllowedMentions { UserIds = [member.Id] });
        await DeleteOriginalResponseAsync();
    }

    [SlashCommand("graduate", "卒業手続きを開始します")]
    public Task GraduateAsync() =>
        RespondAsync("このコマンドはまだ実装されていません。", ephemeral: true);
}
