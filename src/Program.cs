using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RobloxDPITurbo
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Global\RobloxDPITurbo_SingleInstance";
        internal const string ShowExistingMessageName = "VeloDPI_ShowExistingInstance_Msg";
        private static readonly IntPtr HwndBroadcast = new IntPtr(0xFFFF);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        internal static readonly uint ShowExistingInstanceMsg = RegisterWindowMessage(ShowExistingMessageName);

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew = false;
            Mutex instanceMutex = null;
            try
            {
                instanceMutex = new Mutex(true, SingleInstanceMutexName, out createdNew);
            }
            catch (UnauthorizedAccessException)
            {
                createdNew = false;
            }

            if (!createdNew)
            {
                if (instanceMutex != null)
                {
                    instanceMutex.Dispose();
                }

                bool signalled = false;
                if (ShowExistingInstanceMsg != 0)
                {
                    try
                    {
                        signalled = PostMessage(HwndBroadcast, ShowExistingInstanceMsg, IntPtr.Zero, IntPtr.Zero);
                    }
                    catch
                    {
                        signalled = false;
                    }
                }

                if (!signalled)
                {
                    MessageBox.Show(
                        "VeloDPI zaten çalışıyor!\nLütfen sistem tepsisini (sağ alt saat yanındaki kalkan simgesi) kontrol edin.",
                        "VeloDPI",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            try
            {
                try
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    if (!string.IsNullOrEmpty(baseDir) && Directory.Exists(baseDir))
                    {
                        Directory.SetCurrentDirectory(baseDir);
                    }
                }
                catch
                {
                    // Working directory fallback
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                bool isAutoStart = false;
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--autostart", StringComparison.OrdinalIgnoreCase))
                        {
                            isAutoStart = true;
                            break;
                        }
                    }
                }

                Application.Run(new MainForm(isAutoStart));
            }
            finally
            {
                if (instanceMutex != null)
                {
                    try
                    {
                        instanceMutex.ReleaseMutex();
                    }
                    catch
                    {
                    }
                    instanceMutex.Dispose();
                }
            }
        }
    }
}
