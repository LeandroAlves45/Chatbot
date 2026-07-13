# beforeShellExecution (Cursor): bloqueia comandos destrutivos óbvios.

$ErrorActionPreference = 'Stop'

function Write-Allow {
  Write-Output '{"permission":"allow"}'
  exit 0
}

function Write-Deny {
  param([string]$Message)
  @{
    permission    = 'deny'
    user_message  = $Message
    agent_message = $Message
  } | ConvertTo-Json -Compress
  exit 2
}

$raw = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($raw)) { Write-Allow }

try {
  $inputObject = $raw | ConvertFrom-Json
} catch {
  Write-Allow
}

$command = ''
if ($inputObject.PSObject.Properties['command']) {
  $command = [string]$inputObject.command
}
if ([string]::IsNullOrWhiteSpace($command) -and $inputObject.tool_input) {
  $prop = $inputObject.tool_input.PSObject.Properties['command']
  if ($prop -and $prop.Value) { $command = [string]$prop.Value }
}
if ([string]::IsNullOrWhiteSpace($command)) { Write-Allow }

if ($command -like '*rm -rf /*' -or $command -like '*rm -rf ~*' -or $command -like '*rm -rf .*') {
  Write-Deny 'Comando destrutivo bloqueado: apagar diretórios em massa.'
}
if ($command -like '*git push --force*' -or $command -like '*git push -f*') {
  Write-Deny 'Force push bloqueado. Confirma manualmente se for necessário.'
}
if ($command -like '*dotnet ef database drop*') {
  Write-Deny 'Drop de base de dados bloqueado. Executa manualmente se for intencional.'
}
if ($command -like '*DROP TABLE*' -or $command -like '*DROP DATABASE*' -or $command -like '*TRUNCATE*') {
  Write-Deny 'Comando SQL destrutivo bloqueado. Confirma manualmente.'
}
if ($command -like '*chmod -R 777*') {
  Write-Deny 'Permissões inseguras bloqueadas.'
}

Write-Allow
