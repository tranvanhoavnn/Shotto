using System;
using System.Threading;
using System.Windows.Forms;

namespace Shotto
{
    static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        static void Main()
        {
            // Single-instance guard
            bool createdNew;
            _mutex = new Mutex(true, "Shotto_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("Shotto đang chạy rồi.", "Shotto",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new App());
        }
    }
}
