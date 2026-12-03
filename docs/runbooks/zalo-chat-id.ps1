# Finds the chat id of your Zalo bot and (optionally) stores the settings for the local API.
# Before running: open the bot in Zalo and send it any message (for example "hello").
# The token is typed hidden, is never written to the repository and is only sent to the Zalo Bot API.
$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$secure = Read-Host "Zalo bot token" -AsSecureString
$token = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)).Trim()
$base = "https://bot-api.zaloplatforms.com/bot$token"

Write-Host "Waiting up to 30 seconds for a message... send one to the bot now if you have not."
$reply = Invoke-RestMethod -Method Post -Uri "$base/getUpdates" -ContentType "application/json" -Body '{"timeout":"30"}'
$chats = @($reply.result) | Where-Object { $_.message.chat.id } |
    ForEach-Object { [pscustomobject]@{ ChatId = $_.message.chat.id; From = $_.message.from.display_name } } |
    Sort-Object ChatId -Unique
if (-not $chats) {
    Write-Host "No message received. Send the bot a message and run the script again. (A webhook set on the bot also blocks getUpdates.)"
    return
}
$chats | Format-Table -AutoSize

$ids = Read-Host "Chat ids to alert (comma separated, Enter = all listed)"
if (-not $ids) { $ids = ($chats.ChatId -join ",") }

if ((Read-Host "Send a test message now? (y/n)") -eq "y") {
    foreach ($id in $ids.Split(",")) {
        $body = @{ chat_id = $id.Trim(); text = "SmartLiving: tin nhan thu - kenh canh bao da ket noi." } | ConvertTo-Json
        $sent = Invoke-RestMethod -Method Post -Uri "$base/sendMessage" -ContentType "application/json" -Body $body
        Write-Host "Sent to $($id.Trim()): ok=$($sent.ok)"
    }
}

if ((Read-Host "Save for the local API with dotnet user-secrets? (y/n)") -eq "y") {
    $project = Join-Path $PSScriptRoot "..\..\Server\src\SmartLiving.Api"
    @{ "Zalo:BotToken" = $token; "Zalo:ChatIds" = $ids } | ConvertTo-Json | dotnet user-secrets set --project $project
    Write-Host "Saved outside the repository. Restart the local API."
}
Write-Host "For the server put these two lines in /opt/smartliving/.env:  ZALO_BOT_TOKEN=<token>   ZALO_CHAT_IDS=$ids"
