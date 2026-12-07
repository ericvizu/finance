<#
Agenda o backup-db.ps1 no Agendador de Tarefas do Windows: roda de hora em hora, em segundo plano,
e o próprio script só faz backup uma vez por semana (quando acha o Docker ligado).
Rodar uma vez, no PowerShell, depois de clonar o repositório de backups e testar o backup-db.ps1 -Force:
  .\scripts\register-backup-task.ps1
Para remover:  Unregister-ScheduledTask -TaskName "Finance backup" -Confirm:$false
#>
$script = Join-Path $PSScriptRoot "backup-db.ps1"
# conhost --headless roda o PowerShell sem criar janela nenhuma (o -WindowStyle Hidden sozinho ainda pisca na tela)
$action = New-ScheduledTaskAction -Execute "conhost.exe" `
    -Argument "--headless powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$script`""
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(5) -RepetitionInterval (New-TimeSpan -Hours 1)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 10)
Register-ScheduledTask -TaskName "Finance backup" -Action $action -Trigger $trigger -Settings $settings `
    -Description "Backup semanal do banco do Finance (Docker) num repositório git privado" -Force | Out-Null
Write-Host "Tarefa 'Finance backup' agendada (de hora em hora; backup de verdade a cada 7 dias)."
