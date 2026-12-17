using System;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal static class Program
    {
        [STAThread]
        public static int Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var assets = OfficeAssets.Load();
                using (var window = new OfficeWindow())
                {
                    // This overload uses the tower deck, including its solo practice fallback.
                    window.Attach(assets,PlayerProfile.ForCurrentUser());
                    Application.Run(window);
                }
                return 0;
            }
            catch (Exception error)
            {
                MessageBox.Show("无法打开游戏。请检查安装包中的资源和显卡驱动。\n\n" + error.Message,
                    "下班了，捞人！", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
