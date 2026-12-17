using Discord;
using Discord.Net;
using Discord.Interactions;
using Discord.WebSocket;

namespace MPC_DiscordBot.Commands;

// 実行者本人のロールだけを変更する。事前チェックの失敗は本人にのみ返し、変更開始後は公開の応答を編集する。
public sealed class MembershipModule(IConfiguration configuration, ILogger<MembershipModule> logger)
    : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("join", "入部手続きを開始します", runMode: RunMode.Async)]
    public async Task JoinAsync()
    {
        //サーバー外実行およびDM実行の除外
        if (Context.Guild is not {} guild || Context.User is not SocketGuildUser member){
            await RespondAsync("このコマンドはサーバー内で実行してください。", ephemeral: true);
            return;
        }

        // 表示名は変更できるため、ロールは設定されたIDで引く。
        // @everyone と連携サービスなどが管理するロールは、個別の付与対象にできない。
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

        // 案内先が無効なままロールだけ付与しないよう、変更前にチャンネルも検証する。
        if (!ulong.TryParse(settings["RulesChannelId"], out var rulesChannelId) ||
            guild.GetTextChannel(rulesChannelId) is null)
        {
            await RespondAsync("ルールチャンネルが正しく設定されていません。管理者に連絡してください。", ephemeral: true);
            return;
        }

        var welcomeMessage = $"{member.Mention}さん、MPCへようこそ！\nまず初めに\" <#{rulesChannelId}> \"を確認してね！";
        // Discordの初回応答期限（3秒）を超えないよう、ロール変更のAPIを待つ前に応答する。
        // 応答の公開範囲は後から変えられないため、最初から公開し、結果は同じメッセージに反映する。
        await RespondAsync(
            $"サーバー権限を付与中です…\n{welcomeMessage}",
            ephemeral: false,
            allowedMentions: new AllowedMentions { UserIds = [member.Id] });
        try
        {
            await member.AddRoleAsync(role);
        }
        catch (HttpException exception)
        {
            logger.LogWarning(exception, "/join could not add role {RoleId} to user {UserId} in guild {GuildId}",
                roleId, member.Id, guild.Id);
            // 歓迎とチャンネル案内を残すと付与済みと誤解されるため、エラー文で全文を置き換える。
            await ModifyOriginalResponseAsync(message =>
                message.Content = "部員ロールを付与できませんでした。\nエラーが発生しました。管理者に問い合わせてください。");
            return;
        }

        // 別メッセージの送信や元応答の削除はせず、コマンド実行表示に紐づく応答を残す。
        await ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"サーバー権限を付与しました。\n{welcomeMessage}";
            // メンションの表示は残しつつ、受付時に通知したユーザーへ編集で再通知しない。
            message.AllowedMentions = AllowedMentions.None;
        });
    }

    [SlashCommand("graduate", "卒業手続きを開始します", runMode: RunMode.Async)]
    public async Task GraduateAsync()
    {
        //サーバー外実行およびDM実行の除外
        if (Context.Guild is not { } guild || Context.User is not SocketGuildUser member)
        {
            await RespondAsync("このコマンドはサーバー内で実行してください。", ephemeral: true);
            return;
        }

        // /join で付与したロールと、ここで外すロールがずれないよう同じ設定を使う。
        if (!ulong.TryParse(configuration["Commands:Join:MemberRoleId"], out var memberRoleId) ||
            guild.GetRole(memberRoleId) is not { IsEveryone: false, IsManaged: false } memberRole)
        {
            await RespondAsync("部員ロールが正しく設定されていません。管理者に連絡してください。", ephemeral: true);
            return;
        }

        if (!member.Roles.Any(role => role.Id == memberRoleId))
        {
            await RespondAsync("部員ロールを持っている人だけが卒業手続きできます。", ephemeral: true);
            return;
        }

        // 同じIDを許すと、OBロールを付けたつもりでそのロール自体を外してしまう。
        if (!ulong.TryParse(configuration["Commands:Graduate:ObRoleId"], out var obRoleId) ||
            obRoleId == memberRoleId ||
            guild.GetRole(obRoleId) is not { IsEveryone: false, IsManaged: false } obRole)
        {
            await RespondAsync("OBロールが正しく設定されていません。管理者に連絡してください。", ephemeral: true);
            return;
        }

        // 最大2回のロール変更を待つ前に公開で受け付け、完了までは卒業済みと表示しない。
        await RespondAsync("卒業手続きを進めています…", ephemeral: false);
        var hasObRole = member.Roles.Any(role => role.Id == obRoleId);
        try
        {
            // OBロールの付与に失敗しても部員ロールを失わないよう、付与を先に行う。
            // 付与済みなら再付与せず、前回外せなかった部員ロールの解除から続けられる。
            if (!hasObRole)
            {
                await member.AddRoleAsync(obRole);
                hasObRole = true;
            }

            await member.RemoveRoleAsync(memberRole);
        }
        catch (HttpException exception)
        {
            logger.LogWarning(exception,
                "/graduate could not complete role transition for user {UserId} in guild {GuildId} (member role {MemberRoleId}, OB role {ObRoleId})",
                member.Id, guild.Id, memberRoleId, obRoleId);
            // OBロールを付与できなかった場合と、OBロールはあるが部員ロールを外せなかった場合を区別する。
            // 応答は公開のため、APIの例外詳細はログにだけ残す。
            var reason = hasObRole
                ? "OBロールはありますが、部員ロールを外せませんでした。"
                : "OBロールを付与できませんでした。";
            await ModifyOriginalResponseAsync(message =>
                message.Content = $"{reason}\nエラーが発生しました。管理者に問い合わせてください。");
            return;
        }

        // 両方のロールが所定の状態になったら、受付メッセージを卒業のお知らせに置き換える。
        await ModifyOriginalResponseAsync(message =>
        {
            message.Content = $"{member.Mention} は卒業しOBとなりました。\nこれからもよろしく！";
            message.AllowedMentions = new AllowedMentions { UserIds = [member.Id] };
        });
    }
}
