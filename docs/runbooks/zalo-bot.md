# Zalo bot: urgent maintenance alerts

The API sends a message to the configured Zalo chats when a maintenance request is created as **High** or
**Urgent**, or is raised to one of these levels. The message holds the request number, the Mini-House, the room and
the title. It never holds the resident's name or phone number. A Zalo failure is logged and does not affect the
request.

Every configured chat receives the alerts of **all** owners. Use it for the operating team (or a single-owner
installation), not as a per-owner channel.

## 1. Get the token

In Zalo, open the official account **Zalo Bot Manager** and create a bot (the name starts with `Bot`). Zalo sends
the bot token to you as a message. Treat it like a password.

## 2. Get the chat id

Send any message to the bot, then run:

```powershell
powershell -ExecutionPolicy Bypass -File docs/runbooks/zalo-chat-id.ps1
```

The script asks for the token (hidden), lists the chats, can send a test message and can save both values for the
local API.

## 3. Where the two values go

| Environment | Place |
|---|---|
| Local | `dotnet user-secrets` of `Server/src/SmartLiving.Api` (keys `Zalo:BotToken`, `Zalo:ChatIds`); the script does it |
| Server | `/opt/smartliving/.env`: `ZALO_BOT_TOKEN=...` and `ZALO_CHAT_IDS=id1,id2`, then redeploy |

Leave both empty to switch the channel off. Never write the token into `appsettings*.json` or any committed file.

API reference: https://bot.zaloplatforms.com/docs/apis/sendMessage/
