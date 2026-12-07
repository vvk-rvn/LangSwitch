# Installs LangSwitch (see LangSwitch.cs): Ctrl+Shift language switch without the Windows 11 double switch.
# UA: Встановлює LangSwitch (див. LangSwitch.cs): перемикання мови по Ctrl+Shift без подвійного спрацювання Windows 11.
#
# Run in PowerShell AS ADMINISTRATOR, from the user account that will use it:
# UA: Запускати в PowerShell ВІД АДМІНІСТРАТОРА, з облікового запису, який буде ним користуватися:
#   powershell -ExecutionPolicy Bypass -File install.ps1
#
# - builds LangSwitch.exe with the .NET Framework compiler into C:\Program Files\LangSwitch
#   (admin-only folder, so the elevated task cannot be swapped by a non-admin program);
#   UA: збирає LangSwitch.exe компілятором .NET Framework у C:\Program Files\LangSwitch
#   (папка лише для адміністраторів, тож програма без прав не підмінить файл завдання з найвищими правами);
# - turns off the Windows Ctrl+Shift hotkey for this user (takes effect after sign-out / sign-in);
#   UA: вимикає гарячу клавішу Windows Ctrl+Shift для цього користувача (діє після виходу і повторного входу);
# - registers the task "LangSwitch": at logon, highest privileges (needed to work in elevated apps);
#   it also restarts LangSwitch 3 s after unlock / switch back to this user / remote connect:
#   after a session change Windows drops its hidden hotkeys and Ctrl+Shift stops working until a
#   restart (2026-12-07). Restart = the task is run again with "StopExisting".
#   UA: створює завдання "LangSwitch": при вході, з найвищими правами (потрібно для програм, запущених
#   від адміністратора); воно ж перезапускає LangSwitch через 3 с після розблокування / повернення до
#   цього користувача / віддаленого підключення: після зміни сеансу Windows скидає приховані гарячі
#   клавіші, і Ctrl+Shift не працює до перезапуску (2026-12-07). Перезапуск = завдання запускається
#   знову з "StopExisting".
# Remove / UA: Видалення: uninstall.ps1
$ErrorActionPreference = 'Stop'
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Run this script as administrator.' }

$dir = Join-Path $env:ProgramFiles 'LangSwitch'
$exe = Join-Path $dir 'LangSwitch.exe'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force $dir | Out-Null

# Stop the running copy before replacing the exe. / UA: Зупинити запущену копію перед заміною exe.
if (Test-Path $exe) { & $exe --quit; Start-Sleep -Milliseconds 500 }
Get-Process LangSwitch -ErrorAction SilentlyContinue | Stop-Process -Force

& $csc -nologo -target:winexe -optimize "-out:$exe" (Join-Path $PSScriptRoot 'LangSwitch.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

# Windows hotkeys: 3 = none. "Layout Hotkey" (Alt+Shift between layouts of one language) is kept.
# UA: Гарячі клавіші Windows: 3 = немає. "Layout Hotkey" (Alt+Shift між розкладками однієї мови) залишається.
$toggle = 'HKCU:\Keyboard Layout\Toggle'
Set-ItemProperty $toggle -Name 'Hotkey' -Value '3'
Set-ItemProperty $toggle -Name 'Language Hotkey' -Value '3'

$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$xml = @"
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo><Description>Ctrl+Shift input language switch without the Windows 11 double switch (https://github.com/vvk-rvn/LangSwitch)</Description></RegistrationInfo>
  <Triggers>
    <LogonTrigger><Enabled>true</Enabled><UserId>$user</UserId></LogonTrigger>
    <SessionStateChangeTrigger><Enabled>true</Enabled><Delay>PT3S</Delay><StateChange>SessionUnlock</StateChange><UserId>$user</UserId></SessionStateChangeTrigger>
    <SessionStateChangeTrigger><Enabled>true</Enabled><Delay>PT3S</Delay><StateChange>ConsoleConnect</StateChange><UserId>$user</UserId></SessionStateChangeTrigger>
    <SessionStateChangeTrigger><Enabled>true</Enabled><Delay>PT3S</Delay><StateChange>RemoteConnect</StateChange><UserId>$user</UserId></SessionStateChangeTrigger>
  </Triggers>
  <Principals><Principal id="Author"><UserId>$user</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <MultipleInstancesPolicy>StopExisting</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>4</Priority>
    <RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure>
    <Enabled>true</Enabled>
  </Settings>
  <Actions Context="Author"><Exec><Command>$exe</Command></Exec></Actions>
</Task>
"@
Register-ScheduledTask -TaskName 'LangSwitch' -Xml $xml -Force | Out-Null
Start-ScheduledTask -TaskName 'LangSwitch'
Start-Sleep 1
Get-Content (Join-Path $env:ProgramData 'LangSwitch\langswitch.log') -Tail 1
