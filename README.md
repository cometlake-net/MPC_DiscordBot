# MPC_DiscordBot
MPCMAN_BOT_v2のリプレース想定で作ってみました。
従来のプレフィックス方式で呼び出していたコマンドをスラッシュコマンドに移行しました。
また、開発にあたって開発言語とライブラリをDiscord.py(Python)からDiscord.NET(.NET 10, C#)に移行しています。

## 使い方
必要な権限はGuildsだけで大丈夫なはず、GuildMessagesもProgram.csで指定しているので、必要に応じて消してください。
レポジトリをクローンして、`appsettings.json`と`.env`を用意したら`docker compose`してください。本番運用時は`compose.prod.yaml`を使ってね。
```
# .env
DISCORD_TOKEN=<discord bot token>
```
```
docker compose -f compose.prod.yaml up -d --build
```

## コマンド
最低限の`join`,`graduate`,`help`のみ実装しています。

以下コマンド一覧
### 入部退部
#### `Join`
```
@usernameさん、[ServerName]へようこそ！
サーバーの利用権限を付与しました。
まず初めに[RulesChannelName]を確認してね！
```
- `MemberRoleId`で指定したロールを付与します。また、`RulesChannelId`で指定したチャンネルへ案内を行います。

#### `Graduate`
```
@username は卒業しOBとなりました。
これからもよろしく！
```
- `MemberRoleId`で指定したロールを外し、`ObRoleId`で指定したロールを付与します。

### その他
#### `help`
```
スラッシュコマンド一覧
/graduate — 卒業手続きを開始します
/help — スラッシュコマンドの一覧を表示します
/join — 入部手続きを開始します
```
- `InteractionService.SlashCommands`で作ったスラッシュコマンドを一覧表示します。
