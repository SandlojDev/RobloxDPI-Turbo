using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RobloxDPITurbo
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Global\RobloxDPITurbo_SingleInstance";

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

                MessageBox.Show(
                    "RobloxDPI Turbo zaten çalışıyor!\nLütfen sistem tepsisini (sağ alt saat yanındaki kalkan simgesi) kontrol edin.",
                    "RobloxDPI Turbo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
