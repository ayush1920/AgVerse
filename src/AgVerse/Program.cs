using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AgVerse
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_RESTORE = 9;

        [STAThread]
        static void Main(string[] args)
        {
            AntigravityCore.Initialize();

            // Headless launcher mode for Desktop Shortcuts
            // e.g. AgVerse.exe --launch "ProfileName"
            if (args.Length >= 2 && (args[0].Equals("--launch", StringComparison.OrdinalIgnoreCase) ||
                                     args[0].Equals("-l", StringComparison.OrdinalIgnoreCase)))
            {
                string profileName = args[1].Trim();
                try
                {
                    AntigravityCore.LaunchProfile(profileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to launch profile: " + ex.Message, "AgVerse Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            // Prevent duplicate AgVerse GUI instances
            using var singleMutex = new Mutex(true, @"Local\AgVerseSingleInstanceMutex", out bool isFirst);
            if (!isFirst)
            {
                try
                {
                    int me = Process.GetCurrentProcess().Id;
                    foreach (var p in Process.GetProcessesByName("AgVerse"))
                    {
                        if (p.Id != me && p.MainWindowHandle != IntPtr.Zero)
                        {
                            ShowWindow(p.MainWindowHandle, SW_RESTORE);
                            SetForegroundWindow(p.MainWindowHandle);
                            return;
                        }
                    }
                }
                catch { }
                MessageBox.Show("AgVerse is already running. Check the taskbar or system tray.", "AgVerse", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Normal GUI mode
            try
            {
                ApplicationConfiguration.Initialize();
                GlassTheme.SetMode(AntigravityCore.GetThemeMode() == "light" ? ThemeMode.Light : ThemeMode.Dark);
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fatal AgVerse Error:\n" + ex.ToString(), "AgVerse Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
