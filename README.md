# LangSwitch

**UA:** Перемикання мови введення по **Ctrl+Shift** у Windows 11 без «подвійного» спрацювання, коли мова перемикається і одразу повертається назад.
**EN:** **Ctrl+Shift** input language switch for Windows 11 without the "double switch" that flips the language and immediately back.

[Українська](#українська) · [English](#english)

---

## Українська

### Проблема

У Windows 11 (перевірено на збірці 26300) Ctrl+Shift часто «не реагує»: доводиться тиснути кілька разів або утримувати. Насправді мова перемикається **двічі** і повертається на стару. Це стається, коли першим відпущено Shift, а Ctrl через 0–25 мс: друге відпускання Windows сприймає як друге натискання.

Заміри (запис натискань низькорівневим хуком):

| Порядок відпускання | Успішних перемикань |
|---|---|
| Спочатку Ctrl | 100 % |
| Спочатку Shift, Ctrl пізніше ніж через 25 мс | ~70 % |
| Спочатку Shift, Ctrl протягом 25 мс | **29–38 %** |

### Як працює LangSwitch

- Гарячу клавішу Windows Ctrl+Shift вимкнено, перемикає LangSwitch, **рівно один раз**: коли Ctrl і Shift затиснуті разом (без інших клавіш і кнопок миші) і обидві відпущені — у будь-якому порядку.
- Ctrl+Shift+буква, Ctrl+Shift+клік тощо мову не перемикають.
- Перемикає на наступну **мову** і запам'ятовує останню розкладку кожної мови (наприклад, українська/російська в межах однієї мови). Alt+Shift, як і раніше, перемикає розкладки всередині мови.
- Саме перемикання робить служба введення Windows (TSF): кожній розкладці призначається прихована гаряча клавіша Ctrl+Shift+F13, F14, … (таких клавіш на клавіатурі немає), і LangSwitch «натискає» потрібну. Пряме повідомлення вікну (`WM_INPUTLANGCHANGEREQUEST`) браузери на Chromium приймали і за мить повертали стару розкладку.
- Деякі програми (Opera, WhatsApp, SolidWorks) і далі перемикають по Ctrl+Shift самі. LangSwitch бачить це (розкладка змінилася до його перемикання) і не втручається.
- Мова перемикається в потоці вікна, де стоїть курсор введення, а не лише в потоці активного вікна: у чаті Claude desktop набір іде у вбудоване вікно іншого потоку. Якщо воно не перемкнулося за 150 мс, LangSwitch просить його напряму (`WM_INPUTLANGCHANGEREQUEST`); у журналі — рядок `typing goes to another thread`.
- Якщо програма після перемикання вибрала іншу розкладку потрібної мови, LangSwitch це приймає і не тисне вдруге: у Claude desktop повторне натискання перекидало на іншу розкладку (просили «російську під українською» — отримували Ukrainian Enhanced і навпаки). Повтор — лише якщо через 300 мс мова не змінилася зовсім.
- Якщо вікно за 300 мс не перемкнуло мову, LangSwitch один раз натискає іншу приховану клавішу тієї ж мови і запам'ятовує для цієї програми, яка клавіша насправді яку розкладку дає: у Claude desktop клавіші двох українських розкладок діють навпаки. Тож у такій програмі промах буває лише раз, далі одразу натискається правильна клавіша (у журналі — `learned: ...`).
- Тримає гарячу клавішу Windows вимкненою: зміна списку мов (Параметри, `Set-WinUserLanguageList`, скрипти при вході) може знову ввімкнути Ctrl+Shift у Windows, і тоді в «повільних» програмах (Claude desktop) мова перемикається двічі. LangSwitch на старті і кожні 10 с повертає налаштування і змушує Windows його перечитати (`SPI_SETLANGTOGGLE`; буває, що в реєстрі вимкнено, а Windows однаково перемикає), у журналі — рядок `WINDOWS HOTKEY WAS ON AGAIN`. Свої приховані гарячі клавіші перепризначає, коли змінився список розкладок.
- Працює з правами адміністратора — тоді й у програмах, запущених від адміністратора.
- Відстежує тільки Ctrl і Shift; коди інших клавіш не зберігає і не пише в журнал.

### Встановлення

Потрібні Windows 10/11 і .NET Framework 4.x (вже є в системі; компілятор `csc.exe` входить до нього).

1. Завантажте репозиторій (або `git clone https://github.com/vvk-rvn/LangSwitch`).
2. Відкрийте PowerShell **від імені адміністратора** і виконайте:
   ```powershell
   powershell -ExecutionPolicy Bypass -File <шлях>\LangSwitch\install.ps1
   ```
   Скрипт збере `C:\Program Files\LangSwitch\LangSwitch.exe`, вимкне Ctrl+Shift у Windows для поточного користувача і створить завдання «LangSwitch» у Планувальнику (запуск при вході, найвищі права; перезапуск через 3 с після розблокування, зміни користувача чи віддаленого підключення: після зміни сеансу Windows скидає приховані гарячі клавіші LangSwitch).
3. LangSwitch одразу вимикає Ctrl+Shift у Windows. Якщо мова все ж перемикається двічі — вийдіть із Windows і увійдіть знову.

Журнал: `C:\ProgramData\LangSwitch\langswitch.log` (лише коди розкладок, наприклад `04090409` — англійська, `04220422` — українська).

### Видалення

PowerShell від імені адміністратора:
```powershell
powershell -ExecutionPolicy Bypass -File <шлях>\LangSwitch\uninstall.ps1
```
Потім вийдіть і увійдіть знову — Ctrl+Shift знову обробляє Windows.

---

## English

### The problem

On Windows 11 (seen on build 26300) Ctrl+Shift often "does not react": you have to press it several times or hold it. In fact the language is switched **twice** and lands back on the old one. It happens when Shift is released first and Ctrl within 0–25 ms: Windows takes the second release as a second press.

Measurements (key presses recorded with a low-level hook):

| Release order | Successful switches |
|---|---|
| Ctrl first | 100 % |
| Shift first, Ctrl more than 25 ms later | ~70 % |
| Shift first, Ctrl within 25 ms | **29–38 %** |

### How LangSwitch works

- The Windows Ctrl+Shift hotkey is turned off and LangSwitch switches **exactly once**: when Ctrl and Shift are held together (no other key or mouse button in between) and both are released, in any order.
- Ctrl+Shift+letter, Ctrl+Shift+click and the like do not switch.
- It moves to the next **language** and remembers the last layout of each language (e.g. Ukrainian/Russian under one language). Alt+Shift still switches layouts inside a language.
- The switch itself is done by the Windows input service (TSF): every layout gets a hidden hotkey Ctrl+Shift+F13, F14, … (keys a keyboard does not have) and LangSwitch presses the one it needs. A direct message to the window (`WM_INPUTLANGCHANGEREQUEST`) was taken by Chromium browsers and reverted a moment later.
- Some apps (Opera, WhatsApp, SolidWorks) still switch on Ctrl+Shift by themselves. LangSwitch sees that (the layout changed before its own switch) and stays out.
- The language is switched for the thread of the window with the typing cursor, not only the foreground window's thread: in a Claude desktop chat typing goes to an embedded window of another thread. If it has not switched in 150 ms, LangSwitch asks it directly (`WM_INPUTLANGCHANGEREQUEST`); the log shows `typing goes to another thread`.
- If after a switch the app picked another layout of the requested language, LangSwitch accepts it and does not press again: in Claude desktop a second press flipped to the other layout ("Russian under Ukrainian" requested, Ukrainian Enhanced received, and the reverse). It presses again only if the language has not changed at all after 300 ms.
- If the window has not changed the language in 300 ms, LangSwitch presses another hidden key of that language once and remembers, per app, which key really gives which layout: in Claude desktop the keys of the two Ukrainian layouts act swapped. So such an app misses only once, then the right key is pressed at once (log: `learned: ...`).
- Keeps the Windows hotkey off: changing the language list (Settings, `Set-WinUserLanguageList`, logon scripts) can turn Windows' Ctrl+Shift back on, and then "slow" apps (Claude desktop) get switched twice. LangSwitch puts the setting back at start and every 10 s and makes Windows re-read it (`SPI_SETLANGTOGGLE`; the registry can say "off" while Windows still switches); the log then shows `WINDOWS HOTKEY WAS ON AGAIN`. It re-assigns its hidden hotkeys when the layout list changes.
- Runs elevated, so it also works in apps started as administrator.
- Tracks only Ctrl and Shift; codes of other keys are never stored or logged.

### Install

Needs Windows 10/11 and .NET Framework 4.x (already part of Windows; its compiler `csc.exe` is used).

1. Download the repository (or `git clone https://github.com/vvk-rvn/LangSwitch`).
2. Open PowerShell **as administrator** and run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File <path>\LangSwitch\install.ps1
   ```
   The script builds `C:\Program Files\LangSwitch\LangSwitch.exe`, turns off Ctrl+Shift in Windows for the current user and creates the Task Scheduler task "LangSwitch" (at logon, highest privileges; restarted 3 s after unlock, switching back to the user or a remote connect: after a session change Windows drops LangSwitch's hidden hotkeys).
3. LangSwitch turns off Windows' Ctrl+Shift at once. If the language still switches twice, sign out and sign in again.

Log: `C:\ProgramData\LangSwitch\langswitch.log` (layout codes only, e.g. `04090409` English, `04220422` Ukrainian).

### Uninstall

PowerShell as administrator:
```powershell
powershell -ExecutionPolicy Bypass -File <path>\LangSwitch\uninstall.ps1
```
Then sign out and in again: Ctrl+Shift is handled by Windows again.

---

## Ліцензія / License

MIT, див. / see [LICENSE](LICENSE).
