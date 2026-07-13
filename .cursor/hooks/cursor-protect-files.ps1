# PreToolUse (Cursor): protege ficheiros sensíveis, diretórios gerados e secrets no conteúdo.
# Protocolo Cursor: stdout JSON com "permission": "allow" | "deny" | "ask"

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

function Write-Ask {
  param([string]$Message)
  @{
    permission    = 'ask'
    user_message  = $Message
    agent_message = $Message
  } | ConvertTo-Json -Compress
  exit 0
}

function Get-ToolInputValue {
  param([object]$InputObject, [string]$Name)
  if ($null -eq $InputObject -or $null -eq $InputObject.tool_input) { return '' }
  $property = $InputObject.tool_input.PSObject.Properties[$Name]
  if ($null -eq $property -or $null -eq $property.Value) { return '' }
  return [string]$property.Value
}

function Test-LikeAny {
  param([string]$Value, [string[]]$Patterns)
  foreach ($pattern in $Patterns) {
    if ($Value -like $pattern) { return $true }
  }
  return $false
}

function Test-SecretsInContent {
  param([string]$Content)
  if ([string]::IsNullOrWhiteSpace($Content)) { return $null }

  $findings = [System.Collections.Generic.List[string]]::new()
  if ($Content -match 'AKIA[0-9A-Z]{16}') { $findings.Add('AWS access key (AKIA...)') }
  if ($Content -match '(ghp_|gho_|ghs_|ghr_|github_pat_)[a-zA-Z0-9_]{20,}') { $findings.Add('GitHub token') }
  if ($Content -match 'sk-[a-zA-Z0-9]{20,}') { $findings.Add('API key (sk-...)') }
  if ($Content -match '-----BEGIN\s+(RSA |EC |DSA |OPENSSH )?PRIVATE KEY-----') { $findings.Add('private key block') }

  $genericSecret = '(?i)(password|secret|token|api_key|apikey|api_secret)\s*[=:]\s*[''"][^''"]{8,}[''"]'
  $envRef = '(?i)(password|secret|token|api_key|apikey|api_secret)\s*[=:]\s*[''"]?(process\.env|os\.environ|getenv|\$\{|ENV\[|env\()'
  if (($Content -match $genericSecret) -and ($Content -notmatch $envRef)) {
    $findings.Add('hardcoded credential')
  }

  if ($findings.Count -eq 0) { return $null }
  return ($findings -join '; ')
}

$raw = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($raw)) { Write-Allow }

try {
  $inputObject = $raw | ConvertFrom-Json
} catch {
  Write-Allow
}

$filePath = Get-ToolInputValue $inputObject 'file_path'
if ([string]::IsNullOrWhiteSpace($filePath)) { Write-Allow }

$baseName = ((($filePath -replace '\\', '/') -split '/')[-1]).ToLowerInvariant()
$path = ($filePath -replace '\\', '/').ToLowerInvariant()

$protectedPatterns = @(
  '.env', '.env.*', '*.pem', '*.key', '*.crt', '*.p12', '*.pfx',
  'id_rsa', 'id_ed25519', 'credentials.json', '.npmrc', '.pypirc',
  'package-lock.json', 'yarn.lock', 'pnpm-lock.yaml',
  '*.gen.ts', '*.generated.*', '*.min.js', '*.min.css'
)
foreach ($pattern in $protectedPatterns) {
  if ($baseName -like $pattern) {
    Write-Deny "Ficheiro protegido: $baseName (padrão '$pattern')."
  }
}

if (Test-LikeAny $path @('.git/*', '*/.git/*')) { Write-Deny 'Não editar ficheiros dentro de .git/.' }
if (Test-LikeAny $path @('secrets/*', '*/secrets/*')) { Write-Deny 'Não editar ficheiros dentro de secrets/.' }
if (Test-LikeAny $path @('.env', '.env.*', '*/.env', '*/.env.*')) { Write-Deny 'Não editar ficheiros .env.' }
if (Test-LikeAny $path @('.claude/hooks/*', '*/.claude/hooks/*', '.cursor/hooks/*', '*/.cursor/hooks/*')) {
  Write-Deny 'Não editar scripts de hooks.'
}
if (Test-LikeAny $path @('.claude/settings.json', '*/.claude/settings.json', '.claude/settings.local.json', '*/.claude/settings.local.json')) {
  Write-Ask 'A editar settings.json — controla permissões e hooks. Confirma esta alteração.'
}
if (Test-LikeAny $path @('*/backend/infrastructure/database/migrations/*', 'backend/infrastructure/database/migrations/*')) {
  Write-Deny 'Migrations EF Core: usa dotnet ef migrations add {nome}.'
}
if (Test-LikeAny $path @('docker-compose.yml', 'docker-compose.*.yml', '*/docker-compose.yml', '*/docker-compose.*.yml')) {
  Write-Ask 'A editar docker-compose — alterações de infraestrutura requerem revisão.'
}
if (Test-LikeAny $path @('node_modules/*', '*/node_modules/*')) { Write-Deny 'Não escrever em node_modules/.' }
if (Test-LikeAny $path @('bin/*', '*/bin/*', 'obj/*', '*/obj/*')) { Write-Deny 'Não escrever em bin/ ou obj/.' }
if (Test-LikeAny $path @('dist/*', '*/dist/*', 'build/*', '*/build/*')) { Write-Deny 'Não escrever em diretórios de build.' }
if (Test-LikeAny $baseName @('*.wasm', '*.so', '*.dylib', '*.dll', '*.exe', '*.o', '*.a', '*.zip', '*.tar', '*.mp4', '*.pyc')) {
  Write-Deny "Não escrever ficheiros binários ou compilados: $baseName."
}

$toolName = ''
if ($inputObject.PSObject.Properties['tool_name']) {
  $toolName = [string]$inputObject.tool_name
}
$content = ''
if ($toolName -eq 'Write') {
  $content = Get-ToolInputValue $inputObject 'content'
} elseif ($toolName -in @('Edit', 'StrReplace')) {
  $content = Get-ToolInputValue $inputObject 'new_string'
}
$secretFinding = Test-SecretsInContent $content
if ($secretFinding) {
  Write-Ask "Possível secret no conteúdo: $secretFinding. Revisa antes de permitir."
}

Write-Allow
