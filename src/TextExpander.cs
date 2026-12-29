// Text Expander 2.0 - globalne skróty klawiszowe wpisujące tekst (SEB Tools)
// Kompilacja: Build.cmd (csc z .NET Framework 4.8, składnia C# 5)
// Konfiguracja: TextExpander.txt obok programu, linia: Skrót<TAB lub spacja>Tekst
//
// Zmiany względem 1.0:
//  1. Stan Alt/Ctrl/Shift/Win jest odczytywany z systemu (GetAsyncKeyState) w chwili
//     naciśnięcia klawisza głównego - nie "zacina się", gdy puszczenie klawisza trafi
//     do okna administratora lub ekranu blokady.
//  2. Działa także w oknach administratora, gdy program jest uruchomiony jako administrator
//     (autostart przez zadanie w Harmonogramie - menu w zasobniku).
//  3. Po odblokowaniu ekranu, wybudzeniu i co 10 minut hook jest instalowany ponownie
//     (Windows potrafi go po cichu usunąć).
//  4. Wbudowany instalator: uruchomiony spoza folderu z konfiguracją pokazuje okno instalacji;
//     "Text_Expander.exe /uninstall" odinstalowuje (wpis w Aplikacje i funkcje).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Text Expander")]
[assembly: System.Reflection.AssemblyProduct("SEB Tools")]
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.0.0.0")]

namespace TextExpander
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string a = args.Length > 0 ? args[0].ToLowerInvariant() : "";

            if (a == "/uninstall" || a == "/uninstall-quiet")
            {
                if (!Setup.IsAdmin()) { Setup.RunElevated(a); return; }
                Setup.Uninstall(a == "/uninstall-quiet");
                return;
            }

            // uruchomiony spoza folderu z konfiguracją (np. z Pobranych) = tryb instalatora
            if (a == "/setup" || (a == "" && !Setup.ShouldRunTray()))
            {
                if (!Setup.IsAdmin())
                {
                    if (!Setup.RunElevated("/setup"))
                        MessageBox.Show("Instalacja wymaga uprawnień administratora (autostart z najwyższymi uprawnieniami).", Setup.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult r;
                using (SetupForm f = new SetupForm()) r = f.ShowDialog();
                if (r != DialogResult.Retry) return; // Retry = "Uruchom bez instalacji"
            }

            bool created;
            using (Mutex m = new Mutex(true, "SEB_TextExpander_SingleInstance", out created))
            {
                if (!created)
                {
                    // przy "Uruchom ponownie jako administrator" poprzednia kopia właśnie się zamyka
                    try { if (!m.WaitOne(5000)) return; } catch (AbandonedMutexException) { }
                }
                Application.Run(new TrayApp());
            }
        }
    }

    // ================= Instalator wbudowany =================
    static class Setup
    {
        public const string AppName = "Text Expander";
        public const string Version = "2.0.0";
        public const string TaskName = "SEB Text Expander";
        public const string ExeName = "Text_Expander.exe";
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SEB_TextExpander";
        const string OldInnoKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F9655E6-7D58-49B7-8C29-40CF95A8CDAA}_is1";
        public const string Template =
            "# Text Expander 2.0\r\n" +
            "# Każda linia: Skrót<TAB lub spacja>Tekst\r\n" +
            "# Komentarze: linie zaczynające się od \"# \", \"//\" lub \";\"\r\n" +
            "# Modyfikatory: Alt, RAlt (AltGr), Ctrl, RCtrl, Shift, RShift, Win, RWin\r\n" +
            "# Przykłady (usuń \"# \" z początku linii, aby włączyć):\r\n" +
            "# RAlt+D Dzień dobry\r\n" +
            "# Ctrl+Shift+F1 Pozdrawiam serdecznie\r\n";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool DeleteFile(string path);

        public static string SelfPath { get { return Application.ExecutablePath; } }
        public static string SelfDir { get { return Path.GetDirectoryName(SelfPath); } }
        public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName); } }
        public static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
        public static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

        public static bool IsAdmin()
        {
            return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        public static string InstalledLocation()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstKey))
                return k == null ? null : k.GetValue("InstallLocation") as string;
        }

        public static bool IsInstalledHere() { return SamePath(InstalledLocation(), SelfDir); }

        public static bool ShouldRunTray()
        {
            return File.Exists(Path.Combine(SelfDir, "TextExpander.txt")) || IsInstalledHere();
        }

        public static bool RunElevated(string args)
        {
            try { Process.Start(new ProcessStartInfo(SelfPath, args) { UseShellExecute = true, Verb = "runas" }); return true; }
            catch { return false; } // anulowano UAC
        }

        public static int Schtasks(string args)
        {
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
            using (Process p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
        }

        public static bool TaskExists() { try { return Schtasks("/Query /TN \"" + TaskName + "\"") == 0; } catch { return false; } }
        public static void DeleteTask() { try { Schtasks("/Delete /F /TN \"" + TaskName + "\""); } catch { } }
        public static bool CreateTask(string exe)
        {
            string user = Environment.UserDomainName + "\\" + Environment.UserName;
            return Schtasks("/Create /F /TN \"" + TaskName + "\" /SC ONLOGON /RU \"" + user + "\" /RL HIGHEST /IT /DELAY 0000:10 /TR \"\\\"" + exe + "\\\"\"") == 0;
        }

        static void KillOthers()
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExeName)))
                try { if (p.Id != me) { p.Kill(); p.WaitForExit(3000); } } catch { }
        }

        static void DeleteIfExists(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }

        static void MakeShortcut(string lnk, string exe)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            try
            {
                object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
                st.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { "Skróty klawiszowe wpisujące tekst" });
                st.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
                Marshal.FinalReleaseComObject(sc);
            }
            finally { Marshal.FinalReleaseComObject(sh); }
        }

        // wersja 1.0 instalowana przez Inno Setup (per-user) - odinstalowanie po cichu
        static void RemoveOldInnoVersion()
        {
            string un = null;
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(OldInnoKey))
                if (k != null) un = k.GetValue("UninstallString") as string;
            if (string.IsNullOrEmpty(un)) return;
            un = un.Trim().Trim('"');
            if (SamePath(Path.GetDirectoryName(un), SelfDir))
            {
                // instalacja "w miejscu" - deinstalator 1.0 skasowałby działający plik, więc sprzątamy ręcznie
                DeleteIfExists(un);
                DeleteIfExists(Path.ChangeExtension(un, ".dat"));
                string grp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
                DeleteIfExists(Path.Combine(grp, AppName + ".lnk"));
                try { Directory.Delete(grp); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(OldInnoKey, false); } catch { }
                return;
            }
            if (!File.Exists(un)) { try { Registry.CurrentUser.DeleteSubKeyTree(OldInnoKey, false); } catch { } return; }
            using (Process p = Process.Start(new ProcessStartInfo(un, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = false }))
                p.WaitForExit(60000);
            for (int i = 0; i < 40 && File.Exists(un); i++) Thread.Sleep(250); // druga faza deinstalatora Inno
        }

        public static void Install(string folder, bool autostart, bool desktop, bool startMenu)
        {
            folder = Path.GetFullPath(folder);
            KillOthers();
            RemoveOldInnoVersion();
            Directory.CreateDirectory(folder);
            string exe = Path.Combine(folder, ExeName);
            if (!SamePath(exe, SelfPath))
            {
                for (int i = 0; ; i++)
                {
                    try { File.Copy(SelfPath, exe, true); break; }
                    catch (IOException) { if (i >= 20) throw; Thread.Sleep(250); }
                }
                DeleteFile(exe + ":Zone.Identifier"); // znacznik "pobrane z internetu"
            }
            string cfg = Path.Combine(folder, "TextExpander.txt");
            if (!File.Exists(cfg)) File.WriteAllText(cfg, Template, new UTF8Encoding(true)); // istniejąca konfiguracja nigdy nie jest nadpisywana

            DeleteIfExists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), AppName + ".lnk")); // autostart z 1.0
            if (startMenu) MakeShortcut(StartMenuLnk, exe); else DeleteIfExists(StartMenuLnk);
            if (desktop) MakeShortcut(DesktopLnk, exe); else DeleteIfExists(DesktopLnk);
            if (autostart) { if (!CreateTask(exe)) throw new Exception("Nie udało się utworzyć zadania autostartu w Harmonogramie."); }
            else DeleteTask();

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstKey))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "Sebastian (sebarkh)");
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", folder);
                k.SetValue("UninstallString", "\"" + exe + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + exe + "\" /uninstall-quiet");
                k.SetValue("URLInfoAbout", "https://github.com/sebarkh/Text_Expander");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static void Uninstall(bool quiet)
        {
            string dir = SelfDir;
            if (!quiet && MessageBox.Show("Odinstalować Text Expander?\n\nTwój plik konfiguracji TextExpander.txt zostanie zachowany.", AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            KillOthers();
            DeleteTask();
            DeleteIfExists(StartMenuLnk);
            DeleteIfExists(DesktopLnk);
            DeleteIfExists(Path.Combine(dir, "Text_Expander.ico"));
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false); } catch { }
            if (!quiet) MessageBox.Show("Text Expander został odinstalowany.\n\nKonfiguracja pozostała w:\n" + dir, AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            // usunięcie własnego pliku po zakończeniu procesu; folder znika tylko, gdy jest pusty
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + SelfPath + "\" & rmdir \"" + dir + "\" 2>nul")
                { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
        }
    }

    // ================= Okno instalatora =================
    class SetupForm : Form
    {
        static readonly Color Bg = Color.FromArgb(32, 32, 32), Field = Color.FromArgb(48, 48, 48), Muted = Color.FromArgb(160, 160, 160), Accent = Color.FromArgb(0, 120, 212);
        readonly TextBox tbDir;
        readonly CheckBox cbAuto, cbStart, cbDesk;

        public SetupForm()
        {
            string installed = Setup.InstalledLocation();
            bool update = !string.IsNullOrEmpty(installed);
            Text = Setup.AppName + " " + Setup.Version + (update ? " - aktualizacja" : " - instalacja");
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(540, 330); BackColor = Bg; ForeColor = Color.White; Font = new Font("Segoe UI", 10f);
            try { Icon = Icon.ExtractAssociatedIcon(Setup.SelfPath); } catch { }

            PictureBox pic = new PictureBox { Location = new Point(24, 20), Size = new Size(48, 48), SizeMode = PictureBoxSizeMode.Zoom };
            try { pic.Image = Icon.ExtractAssociatedIcon(Setup.SelfPath).ToBitmap(); } catch { }
            Label title = new Label { Text = Setup.AppName, Font = new Font("Segoe UI Semibold", 18f), AutoSize = true, Location = new Point(82, 16) };
            Label sub = new Label { Text = "Wersja " + Setup.Version + "  ·  skróty klawiszowe wpisujące tekst", ForeColor = Muted, AutoSize = true, Location = new Point(85, 52) };

            Label lDir = new Label { Text = "Folder instalacji", ForeColor = Muted, AutoSize = true, Location = new Point(24, 92) };
            tbDir = new TextBox { Location = new Point(24, 116), Width = 440, BackColor = Field, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Text = update ? installed : (File.Exists(Path.Combine(Setup.SelfDir, "TextExpander.txt")) ? Setup.SelfDir : Setup.DefaultDir) };
            Button bBrowse = MakeButton("...", new Point(472, 115), new Size(44, 27), false);
            bBrowse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog { Description = "Wybierz folder instalacji", SelectedPath = tbDir.Text, ShowNewFolderButton = true })
                    if (d.ShowDialog(this) == DialogResult.OK)
                        tbDir.Text = Path.GetFileName(d.SelectedPath).Equals(Setup.AppName, StringComparison.OrdinalIgnoreCase) ? d.SelectedPath : Path.Combine(d.SelectedPath, Setup.AppName);
            };

            cbAuto = MakeCheck("Uruchamiaj przy logowaniu jako administrator", new Point(24, 158), update ? Setup.TaskExists() : true);
            Label hint = new Label { Text = "dzięki temu skróty działają także w oknach administratora", ForeColor = Muted, AutoSize = true, Location = new Point(44, 182), Font = new Font("Segoe UI", 9f) };
            cbStart = MakeCheck("Skrót w menu Start", new Point(24, 208), update ? File.Exists(Setup.StartMenuLnk) : true);
            cbDesk = MakeCheck("Skrót na pulpicie", new Point(24, 236), update ? File.Exists(Setup.DesktopLnk) : false);

            Button bInstall = MakeButton(update ? "Aktualizuj" : "Zainstaluj", new Point(296, 280), new Size(120, 34), true);
            Button bCancel = MakeButton("Anuluj", new Point(424, 280), new Size(92, 34), false);
            Button bPortable = MakeButton("Uruchom bez instalacji", new Point(24, 280), new Size(190, 34), false);
            bInstall.Click += delegate { DoInstall(); };
            bCancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            bPortable.Click += delegate
            {
                try
                {
                    string cfg = Path.Combine(Setup.SelfDir, "TextExpander.txt");
                    if (!File.Exists(cfg)) File.WriteAllText(cfg, Setup.Template, new UTF8Encoding(true));
                    DialogResult = DialogResult.Retry;
                }
                catch (Exception ex) { MessageBox.Show(this, "Nie można zapisać konfiguracji obok programu:\n" + ex.Message, Setup.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            AcceptButton = bInstall; CancelButton = bCancel;
            Controls.AddRange(new Control[] { pic, title, sub, lDir, tbDir, bBrowse, cbAuto, hint, cbStart, cbDesk, bInstall, bCancel, bPortable });
        }

        static Button MakeButton(string text, Point loc, Size size, bool primary)
        {
            Button b = new Button { Text = text, Location = loc, Size = size, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = primary ? Accent : Color.FromArgb(55, 55, 55), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(80, 80, 80);
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(25, 140, 230) : Color.FromArgb(70, 70, 70);
            return b;
        }

        static CheckBox MakeCheck(string text, Point loc, bool on)
        {
            return new CheckBox { Text = text, Location = loc, AutoSize = true, Checked = on, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        }

        void DoInstall()
        {
            string dir = tbDir.Text.Trim();
            if (dir.Length == 0 || !Path.IsPathRooted(dir)) { MessageBox.Show(this, "Podaj pełną ścieżkę folderu.", Setup.AppName); return; }
            try
            {
                UseWaitCursor = true; Enabled = false;
                Setup.Install(dir, cbAuto.Checked, cbDesk.Checked, cbStart.Checked);
                string exe = Path.Combine(dir, Setup.ExeName);
                if (cbAuto.Checked) Setup.Schtasks("/Run /TN \"" + Setup.TaskName + "\"");
                else Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = dir });
                UseWaitCursor = false;
                MessageBox.Show(this, "Gotowe. Ikona programu jest w zasobniku obok zegara.\nKonfiguracja: prawy przycisk na ikonie → Otwórz konfigurację.", Setup.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                UseWaitCursor = false; Enabled = true;
                MessageBox.Show(this, "Instalacja nie powiodła się:\n" + ex.Message, Setup.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // ================= Skrót =================
    class Shortcut
    {
        public string Source;
        public Keys Key;
        public bool LAlt, RAlt, LCtrl, RCtrl, LShift, RShift, LWin, RWin;
        public string Text;
    }

    static class Parser
    {
        public static List<Shortcut> Load(string path)
        {
            List<Shortcut> list = new List<Shortcut>();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("# ") || line == "#" || line.StartsWith("//") || line.StartsWith(";")) continue;
                int sep = -1;
                for (int p = 0; p < line.Length; p++) if (char.IsWhiteSpace(line[p])) { sep = p; break; }
                if (sep < 0) throw new FormatException("Błędny wpis w linii " + (i + 1) + ": " + line);
                Shortcut s = Parse(line.Substring(0, sep).Trim());
                s.Text = line.Substring(sep + 1).TrimStart();
                list.Add(s);
            }
            return list;
        }

        static Shortcut Parse(string src)
        {
            Shortcut s = new Shortcut { Source = src };
            string keyText;
            char c0 = src[0];
            if (c0 == '!' || c0 == '^' || c0 == '+' || c0 == '#')
            {
                // składnia AutoHotkey: !=Alt ^=Ctrl +=Shift #=Win
                int p = 0;
                while (p < src.Length && "!^+#".IndexOf(src[p]) >= 0)
                {
                    switch (src[p]) { case '!': s.LAlt = true; break; case '^': s.LCtrl = true; break; case '+': s.LShift = true; break; case '#': s.LWin = true; break; }
                    p++;
                }
                keyText = src.Substring(p).Trim();
            }
            else
            {
                string[] parts = src.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) throw new FormatException("Nieprawidłowy skrót: " + src);
                keyText = parts[parts.Length - 1].Trim();
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    switch (parts[i].Trim().ToUpperInvariant())
                    {
                        case "ALT": case "LALT": case "LEFTALT": s.LAlt = true; break;
                        case "RALT": case "RIGHTALT": case "ALTGR": s.RAlt = true; break;
                        case "CTRL": case "CONTROL": case "LCTRL": case "LCONTROL": case "LEFTCTRL": case "LEFTCONTROL": s.LCtrl = true; break;
                        case "RCTRL": case "RCONTROL": case "RIGHTCTRL": case "RIGHTCONTROL": s.RCtrl = true; break;
                        case "SHIFT": case "LSHIFT": case "LEFTSHIFT": s.LShift = true; break;
                        case "RSHIFT": case "RIGHTSHIFT": s.RShift = true; break;
                        case "WIN": case "WINDOWS": case "LWIN": case "LWINDOWS": case "LEFTWIN": case "LEFTWINDOWS": s.LWin = true; break;
                        case "RWIN": case "RWINDOWS": case "RIGHTWIN": case "RIGHTWINDOWS": s.RWin = true; break;
                        default: throw new FormatException("Nieznany modyfikator „" + parts[i].Trim() + "” w skrócie: " + src);
                    }
                }
            }
            Keys k;
            if (keyText.Length == 0 || !Enum.TryParse(keyText, true, out k))
                throw new FormatException("Nieznany klawisz „" + keyText + "” w skrócie: " + src);
            if (Hook.IsModifier(k)) throw new FormatException("Brak klawisza głównego w skrócie: " + src);
            s.Key = k;
            return s;
        }
    }

    // ================= Hook klawiatury =================
    class Hook : IDisposable
    {
        const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        const uint LLKHF_INJECTED = 0x10, LLKHF_LOWER_IL_INJECTED = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public UIntPtr dwExtraInfo; }
        delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

        readonly LowLevelKeyboardProc proc;
        IntPtr handle = IntPtr.Zero;
        public List<Shortcut> Shortcuts = new List<Shortcut>();
        public event Action<Shortcut> Fired;

        public Hook() { proc = Callback; Install(); }

        public void Install()
        {
            Uninstall();
            handle = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            if (handle == IntPtr.Zero) throw new InvalidOperationException("Nie udało się zainstalować hooka klawiatury (kod " + Marshal.GetLastWin32Error() + ").");
        }

        void Uninstall()
        {
            if (handle != IntPtr.Zero) { UnhookWindowsHookEx(handle); handle = IntPtr.Zero; }
        }

        public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        public static bool IsModifier(Keys k)
        {
            return k == Keys.Menu || k == Keys.LMenu || k == Keys.RMenu || k == Keys.ControlKey || k == Keys.LControlKey || k == Keys.RControlKey
                || k == Keys.ShiftKey || k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.LWin || k == Keys.RWin;
        }

        IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        KBDLLHOOKSTRUCT d = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                        bool injected = (d.flags & (LLKHF_INJECTED | LLKHF_LOWER_IL_INJECTED)) != 0;
                        Keys key = (Keys)d.vkCode;
                        if (!injected && !IsModifier(key))
                        {
                            Shortcut s = Match(key);
                            if (s != null)
                            {
                                Action<Shortcut> h = Fired;
                                if (h != null) h(s);
                                return new IntPtr(1); // klawisz główny nie trafia do programu
                            }
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(handle, nCode, wParam, lParam);
        }

        Shortcut Match(Keys key)
        {
            // Stan modyfikatorów z systemu - zawsze aktualny, niezależny od zgubionych zdarzeń
            bool lAlt = Down(0xA4), rAlt = Down(0xA5);
            bool lCtrl = Down(0xA2), rCtrl = Down(0xA3);
            bool lShift = Down(0xA0), rShift = Down(0xA1);
            bool lWin = Down(0x5B), rWin = Down(0x5C);
            // AltGr = prawy Alt + sztuczny lewy Ctrl: przy prawym Alcie lewy Ctrl ignorujemy
            if (rAlt) lCtrl = false;
            foreach (Shortcut s in Shortcuts)
            {
                if (s.Key != key) continue;
                if (s.LAlt == lAlt && s.RAlt == rAlt && s.LCtrl == lCtrl && s.RCtrl == rCtrl
                    && s.LShift == lShift && s.RShift == rShift && s.LWin == lWin && s.RWin == rWin)
                    return s;
            }
            return null;
        }

        public void Dispose() { Uninstall(); }
    }

    // ================= Wpisywanie tekstu =================
    static class Sender
    {
        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public KEYBDINPUT ki; public uint pad1, pad2; }
        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);

        const uint KEYEVENTF_KEYUP = 0x2, KEYEVENTF_UNICODE = 0x4;
        static readonly object busy = new object();

        public static void SendAsync(string text, Action<string> onError)
        {
            Thread t = new Thread(delegate()
            {
                if (!Monitor.TryEnter(busy)) return; // poprzednie wpisywanie jeszcze trwa
                try
                {
                    // czekamy, aż użytkownik puści Alt/Ctrl/Shift/Win (maks. 3 s)
                    int waited = 0;
                    while (AnyModifier() && waited < 3000) { Thread.Sleep(10); waited += 10; }
                    if (AnyModifier()) { onError("Nie puszczono klawisza Alt/Ctrl/Shift/Win - tekst nie został wpisany."); return; }
                    Thread.Sleep(40);
                    foreach (char ch in text)
                    {
                        INPUT[] inp = new INPUT[2];
                        inp[0].type = 1; inp[0].ki.wScan = ch; inp[0].ki.dwFlags = KEYEVENTF_UNICODE;
                        inp[1].type = 1; inp[1].ki.wScan = ch; inp[1].ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                        if (SendInput(2, inp, Marshal.SizeOf(typeof(INPUT))) != 2)
                        { onError("Nie udało się wpisać tekstu (kod " + Marshal.GetLastWin32Error() + "). Okno może należeć do administratora."); return; }
                        Thread.Sleep(1);
                    }
                }
                finally { Monitor.Exit(busy); }
            });
            t.IsBackground = true;
            t.Start();
        }

        static bool AnyModifier()
        {
            int[] vks = { 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C };
            foreach (int vk in vks) if (Hook.Down(vk)) return true;
            return false;
        }
    }

    // ================= Zasobnik =================
    class TrayApp : ApplicationContext
    {
        const string TaskName = "SEB Text Expander";
        readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
        readonly string configPath;
        readonly NotifyIcon tray;
        readonly Hook hook;
        readonly FileSystemWatcher watcher;
        readonly System.Windows.Forms.Timer reloadTimer, rehookTimer;
        readonly Control ui;
        readonly ToolStripMenuItem miAutostart;
        readonly bool isAdmin;
        int count;

        public TrayApp()
        {
            configPath = Path.Combine(dir, "TextExpander.txt");
            isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            ui = new Control(); ui.CreateControl();
            if (!File.Exists(configPath))
                File.WriteAllText(configPath, Setup.Template, new UTF8Encoding(true));

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Otwórz konfigurację", null, delegate { try { Process.Start(new ProcessStartInfo(configPath) { UseShellExecute = true }); } catch (Exception ex) { Error(ex.Message); } });
            menu.Items.Add("Przeładuj konfigurację", null, delegate { Reload(true); });
            menu.Items.Add(new ToolStripSeparator());
            miAutostart = new ToolStripMenuItem("Uruchamiaj z Windows jako administrator", null, delegate { ToggleAutostart(); });
            menu.Items.Add(miAutostart);
            if (!isAdmin) menu.Items.Add("Uruchom ponownie jako administrator", null, delegate { RestartAsAdmin(); });
            if (Setup.IsInstalledHere())
                menu.Items.Add("Odinstaluj...", null, delegate
                {
                    try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/uninstall") { UseShellExecute = true, Verb = isAdmin ? "" : "runas" }); } catch { }
                });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Zakończ", null, delegate { ExitThread(); });
            menu.Opening += delegate { miAutostart.Checked = TaskExists(); };

            Icon icon = null;
            try { string ip = Path.Combine(dir, "Text_Expander.ico"); icon = File.Exists(ip) ? new Icon(ip) : Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tray = new NotifyIcon { Icon = icon ?? SystemIcons.Application, Text = "Text Expander", ContextMenuStrip = menu, Visible = true };

            hook = new Hook();
            hook.Fired += delegate(Shortcut s) { Sender.SendAsync(s.Text, delegate(string msg) { Error(msg); }); };

            reloadTimer = new System.Windows.Forms.Timer { Interval = 400 };
            reloadTimer.Tick += delegate { reloadTimer.Stop(); Reload(false); };
            watcher = new FileSystemWatcher(dir, "TextExpander.txt") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size, EnableRaisingEvents = true };
            FileSystemEventHandler changed = delegate { try { ui.BeginInvoke(new Action(delegate { reloadTimer.Stop(); reloadTimer.Start(); })); } catch { } };
            watcher.Changed += changed; watcher.Created += changed;
            watcher.Renamed += delegate { try { ui.BeginInvoke(new Action(delegate { reloadTimer.Stop(); reloadTimer.Start(); })); } catch { } };

            // Windows potrafi po cichu usunąć hook - instalujemy go ponownie
            rehookTimer = new System.Windows.Forms.Timer { Interval = 10 * 60 * 1000 };
            rehookTimer.Tick += delegate { Rehook(); };
            rehookTimer.Start();
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerMode;

            Reload(true);
        }

        void OnSessionSwitch(object s, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.SessionLogon || e.Reason == SessionSwitchReason.ConsoleConnect)
                try { ui.BeginInvoke(new Action(Rehook)); } catch { }
        }

        void OnPowerMode(object s, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) try { ui.BeginInvoke(new Action(Rehook)); } catch { }
        }

        void Rehook()
        {
            try { hook.Install(); } catch (Exception ex) { Error(ex.Message); }
        }

        void Reload(bool showError)
        {
            try
            {
                List<Shortcut> list = Parser.Load(configPath);
                hook.Shortcuts = list;
                count = list.Count;
                SetText("Text Expander - skróty: " + count + (isAdmin ? " (admin)" : ""));
            }
            catch (Exception ex)
            {
                SetText("Text Expander - błąd konfiguracji");
                if (showError) Error(ex.Message);
            }
        }

        void SetText(string t) { tray.Text = t.Length > 63 ? t.Substring(0, 63) : t; }

        void Error(string msg)
        {
            try { ui.BeginInvoke(new Action(delegate { tray.ShowBalloonTip(5000, "Text Expander", msg, ToolTipIcon.Warning); })); } catch { }
        }

        // ---------- autostart jako administrator (zadanie w Harmonogramie) ----------
        static int RunSchtasks(string args, bool elevate)
        {
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args) { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true };
            if (elevate) { psi.UseShellExecute = true; psi.Verb = "runas"; } else psi.UseShellExecute = false;
            using (Process p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
        }

        bool TaskExists()
        {
            try { return RunSchtasks("/Query /TN \"" + TaskName + "\"", false) == 0; } catch { return false; }
        }

        void ToggleAutostart()
        {
            try
            {
                if (TaskExists())
                {
                    if (RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", !isAdmin) == 0) tray.ShowBalloonTip(3000, "Text Expander", "Autostart wyłączony.", ToolTipIcon.Info);
                    return;
                }
                string user = Environment.UserDomainName + "\\" + Environment.UserName;
                string args = "/Create /F /TN \"" + TaskName + "\" /SC ONLOGON /RU \"" + user + "\" /RL HIGHEST /IT /DELAY 0000:10 /TR \"\\\"" + Application.ExecutablePath + "\\\"\"";
                if (RunSchtasks(args, !isAdmin) == 0)
                    tray.ShowBalloonTip(3000, "Text Expander", "Program będzie uruchamiany przy logowaniu jako administrator.", ToolTipIcon.Info);
                else Error("Nie udało się utworzyć zadania autostartu.");
            }
            catch (Exception ex) { Error(ex.Message); }
        }

        void RestartAsAdmin()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });
                ExitThread();
            }
            catch { } // anulowano UAC
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerMode;
            rehookTimer.Stop();
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
            hook.Dispose();
            tray.Visible = false;
            tray.Dispose();
            base.ExitThreadCore();
        }
    }
}
