using Discord;
using Discord.WebSocket;

namespace MPC_DiscordBot;

// Worker は Discord 接続のライフサイクルとログ転送を担当する。
// コマンドの登録・実行は InteractionHandler に任せ、コマンド追加で Worker を変更しない。
public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    DiscordSocketClient client,
    InteractionHandler interactionHandler) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 設定不足ならイベントを購読する前に終了する。
        var token = configuration["DISCORD_TOKEN"]
            ?? throw new InvalidOperationException("DISCORD_TOKEN が設定されていません。");

        // ログインや接続開始時の診断ログもホスト側で拾う。
        client.Log += OnLogAsync;
        try
        {
            // 接続直後の Ready や InteractionCreated を取りこぼさないよう、
            // Gateway 接続を開始する前にモジュールの読み込みとイベント購読を済ませる。
            await interactionHandler.InitializeAsync();
            await client.LoginAsync(TokenType.Bot, token);
            await client.StartAsync();

            // Gateway の受信はクライアントが担うため、ここではホストの停止通知だけを待つ。
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // ホストからの停止要求は正常終了。ほかの起動・実行エラーは握りつぶさない。
        }
        finally
        {
            try
            {
                // 切断時のログも拾えるよう、ログ購読の解除は停止処理の後に行う。
                await client.StopAsync();
            }
            finally
            {
                // 切断処理が失敗しても、共有クライアントにイベント購読を残さない。
                interactionHandler.Detach();
                client.Log -= OnLogAsync;
            }
        }
    }

    // Discord.Net の重大度と例外をホストのログ基盤に引き継ぐ。
    private Task OnLogAsync(LogMessage message)
    {
        var severity = message.Severity switch
        {
            LogSeverity.Critical => LogLevel.Critical,
            LogSeverity.Error => LogLevel.Error,
            LogSeverity.Warning => LogLevel.Warning,
            LogSeverity.Info => LogLevel.Information,
            LogSeverity.Verbose => LogLevel.Debug,
            LogSeverity.Debug => LogLevel.Trace,
            _ => LogLevel.Information
        };

        logger.Log(severity, message.Exception, "[{Source}]{Message}", message.Source, message.Message);

        return Task.CompletedTask;
    }
}
