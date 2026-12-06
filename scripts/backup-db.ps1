<#
Backup do banco do Finance (container do Docker) com envio para a nuvem via rclone.

- Gera um dump do Postgres (pg_dump, formato custom) em $LocalDir, com a data no nome
- Envia para $Remote (ex.: "gdrive:FinanceBackups") com rclone
- Só faz backup se o último tiver mais de $EveryDays dias: pode ser agendado de hora em hora,
  e roda de verdade uma vez por semana, na primeira vez que achar o Docker ligado
- Docker desligado = não faz nada (tenta de novo na próxima execução)
- Guarda os $KeepLocal dumps mais recentes no PC; na nuvem apaga os com mais de $KeepRemoteDays dias
- Registro de tudo em $LocalDir\backup.log

Uso:
  .\scripts\backup-db.ps1              # respeita o intervalo
  .\scripts\backup-db.ps1 -Force       # faz agora
  .\scripts\backup-db.ps1 -Force -NoUpload   # só o dump local (teste)

Restaurar um dump (apaga o que está no banco e põe o conteúdo do arquivo):
  docker cp .\finance-AAAA-MM-DD_HHmm.dump finance-db-1:/tmp/restore.dump
  docker exec finance-db-1 sh -c 'pg_restore -U $POSTGRES_USER -d $POSTGRES_DB --clean --if-exists /tmp/restore.dump'
#>
param(
    [string]$Container = "finance-db-1",
    [string]$LocalDir = (Join-Path $env:USERPROFILE "FinanceBackups"),
    [string]$Remote = "gdrive:FinanceBackups",
    [int]$EveryDays = 7,
    [int]$KeepLocal = 8,
    [int]$KeepRemoteDays = 365,
    [switch]$Force,
    [switch]$NoUpload
)

New-Item -ItemType Directory -Force -Path $LocalDir | Out-Null
$log = Join-Path $LocalDir "backup.log"
function Write-Log([string]$message) {
    "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $message" | Add-Content -Path $log -Encoding utf8
}

# Ainda dentro do intervalo: nada a fazer
$last = Get-ChildItem -Path $LocalDir -Filter "finance-*.dump" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $Force -and $last -and $last.LastWriteTime -gt (Get-Date).AddDays(-$EveryDays)) {
    exit 0
}

# Docker fechado ou banco parado: tenta na próxima vez (sem registrar, para o log não encher de hora em hora)
$running = & docker inspect -f "{{.State.Running}}" $Container 2>$null
if ($LASTEXITCODE -ne 0 -or "$running".Trim() -ne "true") {
    if ($Force) { Write-Log "ERRO: container $Container não está rodando (abra o Docker Desktop)"; Write-Host "Container $Container não está rodando." }
    exit 1
}

# O dump é gerado dentro do container e copiado: passar binário pelo pipe do PowerShell corromperia o arquivo
$name = "finance-$(Get-Date -Format 'yyyy-MM-dd_HHmm').dump"
$file = Join-Path $LocalDir $name
& docker exec $Container sh -c 'pg_dump -U $POSTGRES_USER -d $POSTGRES_DB -Fc -f /tmp/finance-backup.dump'
if ($LASTEXITCODE -ne 0) { Write-Log "ERRO: pg_dump falhou"; exit 1 }
& docker cp "$($Container):/tmp/finance-backup.dump" $file | Out-Null
$copied = $LASTEXITCODE
& docker exec $Container rm -f /tmp/finance-backup.dump | Out-Null
if ($copied -ne 0 -or -not (Test-Path $file) -or (Get-Item $file).Length -lt 1024) {
    Write-Log "ERRO: dump não foi copiado ou veio vazio"
    exit 1
}
$sizeKb = [math]::Round((Get-Item $file).Length / 1KB)
Write-Log "dump ok: $name ($sizeKb KB)"

# Só os mais recentes ficam no PC
Get-ChildItem -Path $LocalDir -Filter "finance-*.dump" | Sort-Object LastWriteTime -Descending |
    Select-Object -Skip $KeepLocal | Remove-Item -Force

if ($NoUpload) {
    Write-Host "Dump local: $file ($sizeKb KB). Envio pulado (-NoUpload)."
    exit 0
}

$rclone = Get-Command rclone -ErrorAction SilentlyContinue
if (-not $rclone) {
    Write-Log "ERRO: rclone não encontrado no PATH; o dump ficou só no PC"
    exit 1
}

& rclone copy $file $Remote
if ($LASTEXITCODE -ne 0) {
    Write-Log "ERRO: envio para $Remote falhou; o dump ficou só no PC"
    exit 1
}
& rclone delete $Remote --min-age "$($KeepRemoteDays)d" --include "finance-*.dump"
Write-Log "enviado para $Remote"
Write-Host "Backup ok: $name ($sizeKb KB) enviado para $Remote"
