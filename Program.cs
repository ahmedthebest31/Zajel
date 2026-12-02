using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Zajel
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch (DllNotFoundException)
            {
                // Not fatal: the window just renders with the default scaling.
            }
            catch (EntryPointNotFoundException)
            {
                // Same: scaling only.
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
