<#
Backup do banco do Finance (container do Docker) num repositório git privado (ex.: GitHub).

- Gera um dump do Postgres (pg_dump, formato custom, já comprimido) dentro de $RepoDir, com a data no nome
- Faz commit e push: o histórico do repositório guarda todos os backups
- Só faz backup se o último tiver mais de $EveryDays dias: pode ser agendado de hora em hora,
  e roda de verdade uma vez por semana, na primeira vez que achar o Docker ligado
- Docker desligado = não faz nada (tenta de novo na próxima execução)
- Registro em $RepoDir\backup.log (fora do git)

Antes de usar: crie um repositório PRIVADO no GitHub (ex.: finance-backups) e clone na pasta $RepoDir.

Uso:
  .\scripts\backup-db.ps1                    # respeita o intervalo
  .\scripts\backup-db.ps1 -Force             # faz agora
  .\scripts\backup-db.ps1 -Force -NoUpload   # só gera o dump (sem commit/push)
  .\scripts\backup-db.ps1 -Force -Label v1.0.0   # rótulo no nome: finance-AAAA-MM-DD_HHmm-v1.0.0.dump

Restaurar um dump (apaga o que está no banco e põe o conteúdo do arquivo):
  docker cp .\finance-AAAA-MM-DD_HHmm.dump finance-db-1:/tmp/restore.dump
  docker exec finance-db-1 sh -c 'pg_restore -U $POSTGRES_USER -d $POSTGRES_DB --clean --if-exists /tmp/restore.dump'
#>
param(
    [string]$Container = "finance-db-1",
    # Padrão: pasta "finance-backups" ao lado do projeto (C:\dev\projects\finance-backups)
    [string]$RepoDir = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) "finance-backups"),
    [int]$EveryDays = 7,
    [switch]$Force,
    [switch]$NoUpload,
    # Rótulo no nome do arquivo, ex.: a versão do app numa release (v1.0.0)
    [string]$Label
)

if (-not (Test-Path (Join-Path $RepoDir ".git"))) {
    Write-Host "A pasta $RepoDir não é um repositório git. Clone nela o seu repositório privado de backups."
    exit 1
}

$log = Join-Path $RepoDir "backup.log"
function Write-Log([string]$message) {
    "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $message" | Add-Content -Path $log -Encoding utf8
}

# O log fica só na máquina
$gitignore = Join-Path $RepoDir ".gitignore"
if (-not (Test-Path $gitignore) -or -not (Select-String -Path $gitignore -Pattern "^backup\.log$" -Quiet)) {
    Add-Content -Path $gitignore -Value "backup.log" -Encoding ascii
}

# Ainda dentro do intervalo: nada a fazer
$last = Get-ChildItem -Path $RepoDir -Filter "finance-*.dump" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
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
$suffix = if ($Label) { "-$Label" } else { "" }
$name = "finance-$(Get-Date -Format 'yyyy-MM-dd_HHmm')$suffix.dump"
$file = Join-Path $RepoDir $name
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

if ($NoUpload) {
    Write-Host "Dump: $file ($sizeKb KB). Commit/push pulados (-NoUpload)."
    exit 0
}

& git -C $RepoDir add -- $name .gitignore
& git -C $RepoDir commit -q -m "backup $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
if ($LASTEXITCODE -ne 0) { Write-Log "ERRO: git commit falhou; o dump ficou só no PC"; exit 1 }
& git -C $RepoDir push -q origin HEAD 2>$null
if ($LASTEXITCODE -ne 0) {
    # O commit fica guardado: o próximo push (manual ou da próxima semana) leva os dois
    Write-Log "ERRO: git push falhou (sem internet ou sem login no GitHub?); o commit ficou local"
    exit 1
}
Write-Log "enviado (git push)"
Write-Host "Backup ok: $name ($sizeKb KB) enviado para o repositório de backups"
