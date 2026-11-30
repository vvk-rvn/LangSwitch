# Removes LangSwitch and gives Ctrl+Shift back to Windows (takes effect after sign-out / sign-in).
# UA: Видаляє LangSwitch і повертає Ctrl+Shift до Windows (діє після виходу і повторного входу).
# Run in PowerShell AS ADMINISTRATOR / UA: Запускати в PowerShell ВІД АДМІНІСТРАТОРА:
#   powershell -ExecutionPolicy Bypass -File uninstall.ps1
$dir = Join-Path $env:ProgramFiles 'LangSwitch'
$exe = Join-Path $dir 'LangSwitch.exe'
Unregister-ScheduledTask -TaskName 'LangSwitch' -Confirm:$false -ErrorAction SilentlyContinue
if (Test-Path $exe) { & $exe --quit; Start-Sleep -Milliseconds 500 }
Get-Process LangSwitch -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item $dir, (Join-Path $env:ProgramData 'LangSwitch') -Recurse -Force -ErrorAction SilentlyContinue

# Hidden "switch to layout" hotkeys Ctrl+Shift+F13.. that LangSwitch assigned (ids 0x10A-0x115).
# UA: Приховані гарячі клавіші "перейти на розкладку" Ctrl+Shift+F13.., які призначив LangSwitch (id 0x10A-0x115).
0x10A..0x115 | ForEach-Object { Remove-Item ('HKCU:\Control Panel\Input Method\Hot Keys\{0:X8}' -f $_) -ErrorAction SilentlyContinue }

# Windows hotkeys back: 2 = Ctrl+Shift. / UA: Повертаємо гарячі клавіші Windows: 2 = Ctrl+Shift.
$toggle = 'HKCU:\Keyboard Layout\Toggle'
Set-ItemProperty $toggle -Name 'Hotkey' -Value '2'
Set-ItemProperty $toggle -Name 'Language Hotkey' -Value '2'
'LangSwitch removed. Sign out and sign in again: Ctrl+Shift is handled by Windows again.'
