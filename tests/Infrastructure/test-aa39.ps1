# AA-39 live check: duplicates are skipped, poison messages end up in the dead-letter queues.
# Needs RabbitMQ with the management plugin, Argus.Web and Agora.Web running (from Visual Studio or Docker).
# Run it from the repository root:  .\tests\Infrastructure\test-aa39.ps1
# It sends 4 test messages: an error report for the demo client (twice), one unreadable message for Argus,
# and one maintenance message for the wrong client into Agora's inbox. Nothing else is touched.
param(
    [string]$RabbitMqUrl = "http://localhost:15672",
    [string]$User = $env:RABBITMQ_USER,
    [string]$Password = $env:RABBITMQ_PASSWORD
)

$ErrorActionPreference = "Stop"

# Same credentials as docker compose: environment variables first, then the .env file.
if ((!$User -or !$Password) -and (Test-Path ".env")) {
    foreach ($line in Get-Content ".env") {
        if ($line -match '^\s*RABBITMQ_USER\s*=\s*(.+)$' -and !$User) { $User = $Matches[1].Trim() }
        if ($line -match '^\s*RABBITMQ_PASSWORD\s*=\s*(.+)$' -and !$Password) { $Password = $Matches[1].Trim() }
    }
}
if (!$User -or !$Password) { throw "Set RABBITMQ_USER and RABBITMQ_PASSWORD (or run from the folder with .env)." }

$auth = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${User}:${Password}"))
$headers = @{ Authorization = "Basic $auth" }

function Invoke-Rabbit([string]$Method, [string]$Path, $Body = $null) {
    $arguments = @{ Method = $Method; Uri = "$RabbitMqUrl/api/$Path"; Headers = $headers; ContentType = "application/json" }
    if ($null -ne $Body) { $arguments.Body = ($Body | ConvertTo-Json -Depth 5 -Compress) }
    Invoke-RestMethod @arguments
}

# Publishes like ArgusPublisher: the message class name as the type, the JSON body with a messageId.
function Send-Message([string]$Exchange, [string]$RoutingKey, [string]$Type, [string]$Json) {
    $result = Invoke-Rabbit POST "exchanges/%2F/$Exchange/publish" @{
        properties       = @{ type = $Type; delivery_mode = 2; content_type = "application/json" }
        routing_key      = $RoutingKey
        payload          = $Json
        payload_encoding = "string"
    }
    if (!$result.routed) { throw "FAIL: $Type was not routed by $Exchange ($RoutingKey). Is the app that declares that queue running?" }
}

function Get-MessageCount([string]$Queue) {
    $info = Invoke-Rabbit GET "queues/%2F/$Queue"
    [int]$info.messages
}

# The management API refreshes its numbers every few seconds, so wait for the count instead of reading it once.
function Wait-ForCount([string]$Queue, [int]$Expected, [int]$TimeoutSeconds = 30) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ((Get-MessageCount $Queue) -ge $Expected) { return }
        Start-Sleep -Seconds 1
    }
    throw "FAIL: $Queue still has fewer than $Expected messages after $TimeoutSeconds s"
}

function New-Json([hashtable]$Fields) {
    $Fields.messageId = [guid]::NewGuid().ToString()
    $Fields.occurredAt = (Get-Date).ToUniversalTime().ToString("o")
    $Fields | ConvertTo-Json -Compress
}

Write-Host "Running AA-39 checks against $RabbitMqUrl ..."
Invoke-Rabbit GET "overview" | Out-Null
foreach ($queue in @("argus.health", "argus.dead", "agora.inbox", "agora.dead")) {
    try { Invoke-Rabbit GET "queues/%2F/$queue" | Out-Null }
    catch { throw "FAIL: queue $queue is missing. Start Argus.Web and Agora.Web once so they declare their queues." }
}
Write-Host "PASS: RabbitMQ and all four queues are there"

# 1. The same message twice: Argus stores it once.
$duplicate = New-Json @{ clientId = "demo"; message = "AA-39 duplicate check $(Get-Date -Format 'HH:mm:ss')"; exceptionType = "Demo.DuplicateCheck"; path = "/aa39" }
Send-Message "argus.ingest" "health.error" "ErrorReported" $duplicate
Send-Message "argus.ingest" "health.error" "ErrorReported" $duplicate
$id = ($duplicate | ConvertFrom-Json).messageId
Write-Host "SENT:  the same ErrorReported twice (MessageId $id)"
Write-Host "       Check: Argus > Errors > Demo client shows it once; the Argus log says 'Skipped duplicate ErrorReported $id'"

# 2. A message nobody can read: Argus sends it straight to argus.dead (retrying can't fix it).
$before = Get-MessageCount "argus.dead"
Send-Message "argus.ingest" "health.error" "NoSuchMessage" "{}"
Wait-ForCount "argus.dead" ($before + 1)
Write-Host "PASS: an unreadable message went to argus.dead"

# 3. A message whose handler always throws: Agora tries 3 times, then it goes to agora.dead.
#    Agora refuses a message addressed to another client, so this one fails on every attempt.
$before = Get-MessageCount "agora.dead"
Send-Message "argus.outbound" "agora.health.maintenance" "MaintenanceModeChanged" (New-Json @{ clientId = "not-agora"; enabled = $true; message = "AA-39 poison message" })
Wait-ForCount "agora.dead" ($before + 1)
Write-Host "PASS: a message that always fails went to agora.dead (the Agora log shows attempts 1 and 2 of 3, then 'dead-lettering it')"

Write-Host "All AA-39 checks passed."