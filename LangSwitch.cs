// LangSwitch: Ctrl+Shift input language switch without the Windows 11 double switch.
// UA: LangSwitch: перемикання мови введення по Ctrl+Shift без подвійного спрацювання Windows 11.
//
// EN: Windows 11 (build 26300) sometimes switches twice on Ctrl+Shift and lands back on the old
//     language: when Shift is released first and Ctrl 0-25 ms later, the second release is taken
//     as a second hotkey press (measured: 29-38% success for that order, 100% when Ctrl is
//     released first). The Windows hotkey is turned off ("Language Hotkey" = 3) and this program
//     does the switch itself, exactly once:
//       - Ctrl and Shift (left or right) are both held, no other key or mouse button in between;
//       - the switch happens when both are released, in any order and with any gap.
//     Target: the next input LANGUAGE, keeping the last layout used in that language
//     (e.g. Ukrainian or Russian under Ukrainian; Alt+Shift still switches layouts inside a language).
//     Only modifier state is tracked; key codes of other keys are never stored or logged.
// UA: Windows 11 (збірка 26300) інколи перемикає по Ctrl+Shift двічі й повертає стару мову:
//     якщо Shift відпущено першим, а Ctrl через 0-25 мс, друге відпускання сприймається як друге
//     натискання (виміряно: 29-38% успіху для такого порядку, 100% коли першим відпущено Ctrl).
//     Гарячу клавішу Windows вимкнено ("Language Hotkey" = 3), а ця програма перемикає сама, рівно раз:
//       - Ctrl і Shift (лівий або правий) затиснуті разом, без інших клавіш і кнопок миші між ними;
//       - перемикання відбувається, коли обидві відпущено, у будь-якому порядку і з будь-якою паузою.
//     Ціль: наступна МОВА введення із запам'ятованою останньою розкладкою цієї мови
//     (наприклад, українська або російська в межах української; Alt+Shift, як і раніше, перемикає
//     розкладки всередині мови). Відстежуються лише модифікатори; коди інших клавіш не зберігаються і не пишуться в журнал.
//
// EN: How it switches: at start it gives every installed layout a hidden Windows hotkey "switch to
//     this layout" (Ctrl+Shift+F13, F14, ... - keys a normal keyboard does not have) and then presses
//     the one it needs with SendInput. Windows' own input service (ctfmon/TSF) does the switch, as for
//     its built-in hotkeys. Sending WM_INPUTLANGCHANGEREQUEST to the window is not enough: Chromium
//     browsers (Opera) took the layout and a moment later put the old one back.
// UA: Як перемикає: на старті кожній встановленій розкладці призначається прихована гаряча клавіша
//     Windows "перейти на цю розкладку" (Ctrl+Shift+F13, F14, ... - таких клавіш на звичайній
//     клавіатурі немає), і програма "натискає" потрібну через SendInput. Перемикає сама служба
//     введення Windows (ctfmon/TSF), як для вбудованих гарячих клавіш. Повідомлення
//     WM_INPUTLANGCHANGEREQUEST вікну недостатньо: браузери на Chromium (Opera) приймали розкладку
//     і за мить повертали стару.
//
// EN: Apps that still switch on Ctrl+Shift by themselves: Opera, WhatsApp and SolidWorks switch when
//     Shift is released while Ctrl is still held, even with the Windows hotkey off. So the layout is
//     noted when Ctrl+Shift goes down and checked 40 ms after the release: if it has already changed,
//     the app did the switch and this program does nothing (otherwise it would be switched twice).
// UA: Програми, які й далі перемикають по Ctrl+Shift самі: Opera, WhatsApp і SolidWorks перемикають
//     у момент відпускання Shift, поки Ctrl ще затиснутий, навіть із вимкненою гарячою клавішею Windows.
//     Тому розкладка запам'ятовується в момент натискання Ctrl+Shift і перевіряється через 40 мс після
//     відпускання: якщо вона вже змінилася, перемкнула сама програма, і LangSwitch нічого не робить
//     (інакше мову було б перемкнуто двічі, назад на стару).
//
// EN: The Windows hotkey can come back on by itself: changing the language list (Settings, or
//     Set-WinUserLanguageList, e.g. a logon script) may rewrite "Keyboard Layout\Toggle". Then Windows
//     switches on Ctrl+Shift too; in fast apps it wins the 40 ms race above, in a busy app (Claude
//     desktop) it applies late, both switch and the language goes back (2026-12-05: most switches
//     logged "switched by the app itself", even in powershell; the registry still said 3, Windows
//     had loaded another value). So the program keeps the Windows hotkey off: at start, every 10 s
//     and after an app "switched by itself" it sets the registry back to 3 if needed and makes Windows
//     re-read it with SPI_SETLANGTOGGLE (no sign-out needed). It also re-assigns its hidden hotkeys
//     when the layout list changes.
// UA: Гаряча клавіша Windows може ввімкнутися знову сама: зміна списку мов (Параметри або
//     Set-WinUserLanguageList, наприклад, скрипт при вході) може переписати "Keyboard Layout\Toggle".
//     Тоді Windows теж перемикає по Ctrl+Shift; у швидких програмах вона встигає за 40 мс, а в
//     зайнятій (Claude desktop) застосовує пізно, перемикають обидві, і мова повертається назад
//     (2026-12-05: більшість перемикань у журналі "switched by the app itself", навіть у powershell;
//     у реєстрі при цьому було 3, а Windows завантажила інше значення). Тому програма тримає гарячу
//     клавішу Windows вимкненою: на старті, кожні 10 с і після "перемкнула сама" за потреби повертає 3
//     у реєстрі й змушує Windows перечитати його через SPI_SETLANGTOGGLE (без виходу з Windows).
//     Також перепризначає свої приховані гарячі клавіші, коли змінився список розкладок.
//
// EN: Run elevated (Task Scheduler, highest privileges), otherwise it neither sees keys nor can
//     switch in windows of elevated apps. install.ps1 / uninstall.ps1 set this up and undo it.
//     Log: %ProgramData%\LangSwitch\langswitch.log (layout codes only). Not in AppData:
//     programs started from a packaged (MSIX) app see their own redirected copy of AppData.
// UA: Запускати з правами адміністратора (Планувальник завдань, найвищі права), інакше програма
//     не бачить клавіш і не може перемикати у вікнах програм, запущених від адміністратора.
//     install.ps1 / uninstall.ps1 налаштовують це і скасовують.
//     Журнал: %ProgramData%\LangSwitch\langswitch.log (лише коди розкладок). Не в AppData: програми,
//     запущені з пакетного (MSIX) застосунку, бачать власну перенаправлену копію AppData.
//
//   LangSwitch.exe          run (single instance)        / запуск (лише один екземпляр)
//   LangSwitch.exe --quit   stop the running instance    / зупинити запущений екземпляр
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class LangSwitch
{
    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }

    // INPUT for SendInput, keyboard variant; the union is padded to the size of MOUSEINPUT.
    // UA: INPUT для SendInput, варіант клавіатури; об'єднання доповнене до розміру MOUSEINPUT.
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public KEYBDINPUT ki; public long pad1; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint tid);
    [DllImport("user32.dll")] static extern int GetKeyboardLayoutList(int n, [Out] IntPtr[] list);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("imm32.dll")] static extern bool ImmSetHotKey(uint id, uint mods, uint vk, IntPtr hkl);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint uiParam, IntPtr pv, uint winIni);
    const uint SPI_SETLANGTOGGLE = 0x5B;
    [StructLayout(LayoutKind.Sequential)]
    struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public int left, top, right, bottom; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO info);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    const uint WM_INPUTLANGCHANGEREQUEST = 0x50;

    // The thread that gets the typing: the one of the focused window, which may be a child window of
    // another thread or process (an embedded web view) inside the foreground window. The input language
    // is per thread, so this is the one to read and check. 2026-12-07: in a Claude desktop chat the
    // foreground thread switched every time while typing went on in the old language.
    // UA: Потік, який отримує набір: потік вікна з фокусом; це може бути дочірнє вікно іншого потоку чи
    // процесу (вбудований веб-перегляд) усередині активного вікна. Мова введення своя в кожного потоку,
    // тож читаємо й перевіряємо саме його. 2026-12-07: у чаті Claude desktop потік активного вікна щоразу
    // перемикався, а набір ішов старою мовою.
    static uint FocusThread(out IntPtr focus, out uint fgTid, out uint pid)
    {
        IntPtr fg = GetForegroundWindow();
        fgTid = GetWindowThreadProcessId(fg, out pid);
        focus = IntPtr.Zero;
        if (fg == IntPtr.Zero) return 0;
        var gi = new GUITHREADINFO { cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)) };
        if (GetGUIThreadInfo(fgTid, ref gi) && gi.hwndFocus != IntPtr.Zero)
        {
            uint fpid;
            uint ftid = GetWindowThreadProcessId(gi.hwndFocus, out fpid);
            if (ftid != 0) { focus = gi.hwndFocus; pid = fpid; return ftid; }
        }
        focus = fg;
        return fgTid;
    }
    static readonly HashSet<string> focusNoted = new HashSet<string>();

    const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    const uint LLKHF_INJECTED = 0x10, LLKHF_UP = 0x80;
    const uint KEYEVENTF_KEYUP = 2;
    // Hidden hotkeys: ids 0x10A.. ("switch to layout" range 0x100-0x11F), Ctrl+Shift (either side) + F13...F24.
    // UA: Приховані гарячі клавіші: id 0x10A.. (діапазон "перейти на розкладку" 0x100-0x11F), Ctrl+Shift (будь-який бік) + F13...F24.
    const uint HotkeyId0 = 0x10A, HotkeyMods = 0xC006, VK_F13 = 0x7C;
    const int MaxLayouts = 12;

    static IntPtr kbHook, mouseHook;
    static HookProc kbProc = KeyboardCallback, mouseProc = MouseCallback;   // kept alive for the hooks / UA: тримаємо живими для хуків
    static bool lCtrl, rCtrl, lShift, rShift, armed, spoiled;
    static readonly Dictionary<int, IntPtr> lastLayoutOfLang = new Dictionary<int, IntPtr>();
    static readonly Dictionary<IntPtr, ushort> keyOfLayout = new Dictionary<IntPtr, ushort>();
    static Control ui;
    static string logPath;
    static IntPtr armLayout;   // layout of the foreground window when Ctrl+Shift went down / UA: розкладка активного вікна в момент натискання Ctrl+Shift
    static uint armTid;
    static readonly System.Windows.Forms.Timer delay = CreateDelay();
    const int DelayMs = 40;

    static System.Windows.Forms.Timer CreateDelay()
    {
        var t = new System.Windows.Forms.Timer { Interval = DelayMs };
        t.Tick += (s, e) => { t.Stop(); SwitchLanguage(); };
        return t;
    }

    // Layout of the thread; while our last switch is still being applied, the one we asked for.
    // UA: Розкладка потоку; поки наше останнє перемикання ще застосовується - та, яку ми запросили.
    static IntPtr CurrentLayout(uint tid)
    {
        return (check.Enabled && wantTid == tid) ? wantHkl : GetKeyboardLayout(tid);
    }

    static bool AnyCtrl { get { return lCtrl || rCtrl; } }
    static bool AnyShift { get { return lShift || rShift; } }

    [STAThread]
    static int Main(string[] args)
    {
        var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "LangSwitch_Quit");
        if (args.Length > 0 && args[0] == "--quit") { quit.Set(); return 0; }

        bool first;
        var single = new Mutex(true, "LangSwitch_Running", out first);
        if (!first) return 1;

        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LangSwitch");
        Directory.CreateDirectory(dir);
        logPath = Path.Combine(dir, "langswitch.log");
        try { if (File.Exists(logPath) && new FileInfo(logPath).Length > 512 * 1024) File.Delete(logPath); } catch { }

        ui = new Control();
        ui.CreateControl();

        IntPtr mod = GetModuleHandle(null);
        kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, kbProc, mod, 0);
        mouseHook = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, mod, 0);
        Log("start, keyboard hook " + (kbHook != IntPtr.Zero) + ", mouse hook " + (mouseHook != IntPtr.Zero)
            + ", elevated " + new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
                .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator));
        if (kbHook == IntPtr.Zero) return 2;
        AssignHotkeys(Layouts());
        KeepWindowsHotkeyOff(true);
        guard.Start();
        Microsoft.Win32.SystemEvents.SessionSwitch += (s, e) =>
        {
            string reason = e.Reason.ToString();
            try { ui.BeginInvoke((Action)(() => OnSessionSwitch(reason))); } catch { }
        };

        ThreadPool.RegisterWaitForSingleObject(quit, (s, t) => ui.BeginInvoke((Action)Application.Exit), null, -1, true);
        Application.Run();

        UnhookWindowsHookEx(kbHook);
        if (mouseHook != IntPtr.Zero) UnhookWindowsHookEx(mouseHook);
        Log("stop");
        GC.KeepAlive(single);
        return 0;
    }

    static IntPtr[] Layouts()
    {
        int n = GetKeyboardLayoutList(0, null);
        var list = new IntPtr[n];
        GetKeyboardLayoutList(n, list);
        return list;
    }

    // (Re)assign the hidden hotkeys to the current layout list; also called when a layout was added.
    // UA: (Пере)призначити приховані гарячі клавіші поточному списку розкладок; також коли розкладку додано.
    static void AssignHotkeys(IntPtr[] list)
    {
        keyOfLayout.Clear();
        var parts = new List<string>();
        for (int i = 0; i < list.Length && i < MaxLayouts; i++)
        {
            uint vk = VK_F13 + (uint)i;
            bool ok = ImmSetHotKey(HotkeyId0 + (uint)i, HotkeyMods, vk, list[i]);
            if (ok) keyOfLayout[list[i]] = (ushort)vk;
            parts.Add(((long)list[i]).ToString("X8") + "=F" + (13 + i) + (ok ? "" : "(failed)"));
        }
        Log("hotkeys " + string.Join(" ", parts));
        assignedList = ListKey(list);
    }

    static string assignedList = "";
    static string ListKey(IntPtr[] list)
    {
        var s = new List<string>();
        foreach (var h in list) s.Add(((long)h).ToString("X"));
        return string.Join(",", s);
    }

    // Re-assign the hidden hotkeys if the layout list changed (e.g. a logon script re-applied it).
    // UA: Перепризначити приховані гарячі клавіші, якщо список розкладок змінився (наприклад, його перезастосував скрипт при вході).
    static void RefreshHotkeys(IntPtr[] list)
    {
        bool known = ListKey(list) == assignedList;
        foreach (var h in list) if (!keyOfLayout.ContainsKey(h) && keyOfLayout.Count < MaxLayouts) known = false;
        if (!known) AssignHotkeys(list);
    }

    // Keep the Windows Ctrl+Shift / Alt+Shift language hotkey off ("Hotkey" and "Language Hotkey" = 3;
    // "Layout Hotkey" is left alone) and make Windows re-read them with SPI_SETLANGTOGGLE every time.
    // The re-read matters more than the registry: on 2026-12-05 the registry already said 3, yet Windows
    // still switched on Ctrl+Shift until the re-read (the setting it had loaded was different, most
    // likely after the language list was re-applied at logon). The call is cheap, so it is made at
    // start, every 10 s and after an app "switched by itself"; the log gets a line only at start and
    // when the registry had to be corrected.
    // UA: Тримати гарячу клавішу мови Windows вимкненою ("Hotkey" і "Language Hotkey" = 3; "Layout Hotkey"
    // не чіпаємо) і щоразу змушувати Windows перечитати їх через SPI_SETLANGTOGGLE. Перечитування
    // важливіше за реєстр: 2026-12-05 у реєстрі вже було 3, а Windows і далі перемикала по Ctrl+Shift,
    // доки не перечитала (завантажене в неї налаштування було іншим, найімовірніше після повторного
    // застосування списку мов при вході). Виклик дешевий, тому робиться на старті, кожні 10 с і після
    // того, як програма "перемкнула сама"; у журнал - лише на старті та коли реєстр довелося виправити.
    static void KeepWindowsHotkeyOff(bool logAlways)
    {
        try
        {
            string hk, lhk;
            bool fixedReg = false;
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Keyboard Layout\Toggle"))
            {
                hk = Convert.ToString(key.GetValue("Hotkey"));
                lhk = Convert.ToString(key.GetValue("Language Hotkey"));
                if (hk != "3" || lhk != "3")
                {
                    key.SetValue("Hotkey", "3", Microsoft.Win32.RegistryValueKind.String);
                    key.SetValue("Language Hotkey", "3", Microsoft.Win32.RegistryValueKind.String);
                    fixedReg = true;
                }
            }
            bool ok = SystemParametersInfo(SPI_SETLANGTOGGLE, 0, IntPtr.Zero, 0);
            if (!ok || fixedReg || logAlways)
            {
                string was = "Hotkey=" + (hk == "" ? "none" : hk) + ", Language Hotkey=" + (lhk == "" ? "none" : lhk);
                Log((fixedReg ? "WINDOWS HOTKEY WAS ON AGAIN (" + was + "), set to 3 and reloaded" : "windows hotkey off (" + was + "), reloaded")
                    + (ok ? "" : " - FAILED, error " + Marshal.GetLastWin32Error()));
            }
        }
        catch (Exception e) { Log("hotkey guard error: " + e.Message); }
    }

    // After a session change (lock / unlock, switch user, sign-in on another session, remote desktop)
    // Windows dropped the hidden hotkeys: from 2026-12-07 22:07 every Ctrl+Shift+F13.. press did
    // nothing until LangSwitch was restarted. So on unlock / connect / logon they are assigned again,
    // and the Windows hotkey is re-read, at 2 s and again at 15 s (the input service may restart late).
    // UA: Після зміни сеансу (блокування / розблокування, зміна користувача, вхід в інший сеанс,
    // віддалений робочий стіл) Windows скидала приховані гарячі клавіші: з 2026-12-07 22:07 кожне
    // натискання Ctrl+Shift+F13.. нічого не робило, доки LangSwitch не перезапустили. Тому після
    // розблокування / підключення / входу вони призначаються знову, а налаштування гарячої клавіші
    // Windows перечитується, на 2 с і ще раз на 15 с (служба введення може перезапуститися пізно).
    static readonly System.Windows.Forms.Timer heal = CreateHeal();
    static int healStep;
    static System.Windows.Forms.Timer CreateHeal()
    {
        var t = new System.Windows.Forms.Timer();
        t.Tick += (s, e) =>
        {
            t.Stop();
            AssignHotkeys(Layouts());
            KeepWindowsHotkeyOff(true);
            if (++healStep < 2) { t.Interval = 13000; t.Start(); }
        };
        return t;
    }

    static void OnSessionSwitch(string reason)
    {
        Log("session: " + reason);
        if (reason == "SessionUnlock" || reason == "ConsoleConnect" || reason == "RemoteConnect"
            || reason == "SessionLogon" || reason == "SessionRemoteControl")
        {
            healStep = 0; heal.Stop(); heal.Interval = 2000; heal.Start();
        }
    }

    static readonly System.Windows.Forms.Timer guard = CreateGuard();
    static System.Windows.Forms.Timer CreateGuard()
    {
        var t = new System.Windows.Forms.Timer { Interval = 10000 };
        t.Tick += (s, e) => { KeepWindowsHotkeyOff(false); RefreshHotkeys(Layouts()); };
        return t;
    }

    static IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
            // Skip injected keys (our own SendInput too) and the fake LCtrl (scan 0x21D) Windows sends for AltGr layouts.
            // UA: Пропускаємо штучні натискання (і наш SendInput) та фальшивий LCtrl (scan 0x21D), який Windows шле для розкладок з AltGr.
            if ((k.flags & LLKHF_INJECTED) == 0 && (k.scanCode & 0x200) == 0)
                OnKey(k.vkCode, (k.flags & LLKHF_UP) == 0);
        }
        return CallNextHookEx(kbHook, nCode, wParam, lParam);
    }

    static IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            // Any button down or wheel while the keys are held: it is a shortcut, not a switch.
            // UA: Будь-яка кнопка або коліщатко миші при затиснутих клавішах: це комбінація, а не перемикання.
            int m = wParam.ToInt32();
            if (m == 0x201 || m == 0x204 || m == 0x207 || m == 0x20B || m == 0x20A || m == 0x20E)
                if (AnyCtrl || AnyShift) { spoiled = true; armed = false; }
        }
        return CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }

    static void OnKey(uint vk, bool down)
    {
        bool isMod = true;
        switch (vk)
        {
            case 0xA2: lCtrl = down; break;
            case 0xA3: rCtrl = down; break;
            case 0xA0: lShift = down; break;
            case 0xA1: rShift = down; break;
            // Generic VK_CONTROL / VK_SHIFT duplicates, sides come separately. / UA: Загальні дублікати, лівий і правий приходять окремо.
            case 0x11: case 0x10: return;
            default: isMod = false; break;
        }
        if (!isMod)
        {
            if (down && (AnyCtrl || AnyShift)) { spoiled = true; armed = false; }
            return;
        }
        if (down)
        {
            if (AnyCtrl && AnyShift && !spoiled && !armed)
            {
                armed = true;
                uint pid, fgTid; IntPtr focus;
                armTid = FocusThread(out focus, out fgTid, out pid);
                armLayout = CurrentLayout(armTid);
            }
        }
        else if (!AnyCtrl && !AnyShift)
        {
            bool go = armed && !spoiled;
            armed = false; spoiled = false;
            if (go) { delay.Stop(); delay.Start(); }
        }
    }

    static void SwitchLanguage()
    {
        try
        {
            uint pid, fgTid; IntPtr focus;
            uint tid = FocusThread(out focus, out fgTid, out pid);
            if (tid == 0) return;

            IntPtr cur = CurrentLayout(tid);
            string app;
            try { app = Process.GetProcessById((int)pid).ProcessName; } catch { app = "pid " + pid; }
            if (tid != fgTid && focusNoted.Add(app))
            {
                uint fpid; GetWindowThreadProcessId(GetForegroundWindow(), out fpid);
                string fgApp;
                try { fgApp = Process.GetProcessById((int)fpid).ProcessName; } catch { fgApp = "pid " + fpid; }
                Log(app + ": typing goes to another thread than the foreground window (" + fgApp + "), layout there "
                    + Hex(GetKeyboardLayout(tid)) + ", foreground thread " + Hex(GetKeyboardLayout(fgTid)));
            }
            // The app already switched by itself: do nothing. / UA: Програма вже перемкнула сама: нічого не робимо.
            if (tid == armTid && cur != armLayout)
            {
                lastLayoutOfLang[(int)((long)armLayout & 0xFFFF)] = armLayout;
                Log(app + ": " + ((long)armLayout).ToString("X8") + " -> " + ((long)cur).ToString("X8") + " switched by the app itself, nothing to do");
                // Maybe it was Windows, not the app: make sure its hotkey is off.
                // UA: Можливо, це була Windows, а не програма: переконатися, що її гарячу клавішу вимкнено.
                KeepWindowsHotkeyOff(false);
                return;
            }
            var list = Layouts();
            RefreshHotkeys(list);

            int curLang = (int)((long)cur & 0xFFFF);
            lastLayoutOfLang[curLang] = cur;

            // Next language (low word of HKL), its last used layout or the first one.
            // UA: Наступна мова (молодше слово HKL), її остання використана розкладка або перша.
            var langs = new List<int>();
            foreach (var h in list) { int l = (int)((long)h & 0xFFFF); if (!langs.Contains(l)) langs.Add(l); }
            if (langs.Count < 2) return;
            int next = langs[(langs.IndexOf(curLang) + 1) % langs.Count];

            IntPtr hkl = IntPtr.Zero;
            IntPtr remembered;
            if (lastLayoutOfLang.TryGetValue(next, out remembered) && Array.IndexOf(list, remembered) >= 0) hkl = remembered;
            else foreach (var h in list) if (((long)h & 0xFFFF) == next) { hkl = h; break; }

            PressHotkey(hkl);
            StartCheck(cur, hkl, tid, fgTid, focus);
            Log(app + ": " + ((long)cur).ToString("X8") + " -> " + ((long)hkl).ToString("X8"));
        }
        catch (Exception e) { Log("error: " + e.Message); }
    }

    // Ctrl+Shift+F13.. for the layout, sent as left Ctrl / left Shift; all physical keys are up by now.
    // UA: Ctrl+Shift+F13.. для розкладки, через лівий Ctrl / лівий Shift; фізичні клавіші вже відпущені.
    static void PressHotkey(IntPtr hkl)
    {
        ushort fk;
        if (!keyOfLayout.TryGetValue(hkl, out fk)) { Log("no hotkey for " + ((long)hkl).ToString("X8")); return; }
        ushort[] vks = { 0xA2, 0xA0, fk, fk, 0xA0, 0xA2 };
        var inputs = new INPUT[vks.Length];
        for (int i = 0; i < vks.Length; i++)
            inputs[i] = new INPUT { type = 1, ki = new KEYBDINPUT { vk = vks[i], flags = i < 3 ? 0 : KEYEVENTF_KEYUP } };
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT))) != inputs.Length)
            Log("SendInput failed, error " + Marshal.GetLastWin32Error());
    }

    // Check after a switch, up to 3 s. Until it ends the requested layout counts as current
    // (CurrentLayout), so a busy app that applies the change late does not make the next Ctrl+Shift
    // pick the wrong language.
    // - The window shows the requested layout: done.
    // - It shows another layout of the requested LANGUAGE: the app chose it; accepted, nothing more is
    //   pressed. Pressing the hotkey again here flips to the other layout of that language: in Claude
    //   desktop "EN -> RU under Ukrainian" ended on Ukrainian Enhanced and the reverse, every time,
    //   when the hotkey was pressed a second time at 150 ms (2026-12-04 .. 12-07).
    // - Still the old language at 600 ms: the hotkey is pressed once more.
    // Every change seen during the check is logged with its time, to see how slow an app is.
    // UA: Перевірка після перемикання, до 3 с. Доки вона триває, поточною вважається запитана розкладка
    // (CurrentLayout), тож зайнята програма, яка застосовує зміну пізно, не змусить наступний Ctrl+Shift
    // вибрати не ту мову.
    // - Вікно показує запитану розкладку: готово.
    // - Показує іншу розкладку запитаної МОВИ: її вибрала програма; приймаємо, більше нічого не тиснемо.
    //   Повторне натискання тут перемикає на іншу розкладку цієї мови: у Claude desktop "EN -> RU під
    //   українською" щоразу закінчувалося на Ukrainian Enhanced і навпаки, коли гаряча клавіша
    //   натискалася вдруге на 150 мс (2026-12-04 .. 12-07).
    // - На 600 мс досі стара мова: гаряча клавіша натискається ще раз.
    // Кожна зміна під час перевірки пишеться в журнал із часом, щоб бачити, наскільки програма повільна.
    const int CheckMs = 3000, RetryMs = 600;
    static readonly System.Windows.Forms.Timer check = CreateCheck();
    static readonly Stopwatch checkClock = new Stopwatch();
    static IntPtr wantHkl, fromHkl, seenHkl, wantFocus;
    static uint wantTid, wantFgTid;
    static bool retried, posted;

    static int Lang(IntPtr hkl) { return (int)((long)hkl & 0xFFFF); }
    static string Hex(IntPtr hkl) { return ((long)hkl).ToString("X8"); }

    static void StartCheck(IntPtr from, IntPtr want, uint tid, uint fgTid, IntPtr focus)
    {
        fromHkl = from; seenHkl = from; wantHkl = want; wantTid = tid; wantFgTid = fgTid; wantFocus = focus;
        retried = false; posted = false;
        checkClock.Restart();
        check.Stop(); check.Start();
    }

    static System.Windows.Forms.Timer CreateCheck()
    {
        var t = new System.Windows.Forms.Timer { Interval = 30 };
        t.Tick += (s, e) =>
        {
            uint pid;
            if (GetWindowThreadProcessId(GetForegroundWindow(), out pid) != wantFgTid) { t.Stop(); return; }
            long ms = checkClock.ElapsedMilliseconds;
            IntPtr now = GetKeyboardLayout(wantTid);
            if (now != seenHkl)
            {
                seenHkl = now;
                if (now != wantHkl || ms > 150) Log("  +" + ms + " ms: window " + Hex(now));
            }
            if (now == wantHkl) { t.Stop(); return; }
            if (Lang(now) == Lang(wantHkl))
            {
                // Right language, the app picked the layout: wait a little in case it settles, then accept.
                // UA: Мова правильна, розкладку вибрала програма: трохи чекаємо, раптом зміниться, потім приймаємо.
                if (ms >= RetryMs) { Log("  language OK, the app keeps layout " + Hex(now)); t.Stop(); }
                return;
            }
            // Typing goes to a child window of another thread and it has not switched in 150 ms: ask that
            // window directly. / UA: Набір іде в дочірнє вікно іншого потоку, і воно не перемкнулося за
            // 150 мс: просимо це вікно напряму.
            if (!posted && ms >= 150 && wantTid != wantFgTid && Lang(now) == Lang(fromHkl))
            {
                posted = true;
                PostMessage(wantFocus, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, wantHkl);
                Log("  focus window not switched in " + ms + " ms, sent it WM_INPUTLANGCHANGEREQUEST");
            }
            if (!retried && ms >= RetryMs && Lang(now) == Lang(fromHkl))
            {
                retried = true;
                // The hidden hotkeys may have been dropped (session change): assign them again first.
                // UA: Приховані гарячі клавіші могли скинутися (зміна сеансу): спочатку призначити знову.
                Log("  not applied in " + ms + " ms, re-assigning the hotkeys and pressing again");
                AssignHotkeys(Layouts());
                PressHotkey(wantHkl);
            }
            if (ms >= CheckMs) { Log("  FAILED, window still " + Hex(now)); t.Stop(); }
        };
        return t;
    }

    static void Log(string s)
    {
        try { File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + s + Environment.NewLine); } catch { }
    }
}
