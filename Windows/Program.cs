using System;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SteamPlatform.Initialize(args);
            bool running = false;
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs eventArgs)
            {
                var ex = eventArgs.ExceptionObject as Exception;
                if (ex != null) ClientLog.WriteCrash(ex, running ? "运行期间（后台线程）" : "启动初始化（后台线程）");
            };
            try
            {
                var assets = OfficeAssets.Load();
                using (var window = new OfficeWindow())
                {
                    // This overload uses the tower deck, including its solo practice fallback.
                    window.Attach(assets,PlayerProfile.ForCurrentUser());
                    running = true;
                    Application.Run(window);
                }
                return 0;
            }
            catch (Exception error)
            {
                string log = ClientLog.WriteCrash(error, running ? "游戏运行期间" : "启动初始化");
                string header = running
                    ? "游戏运行期间发生意外错误，已停止运行。"
                    : "无法打开游戏。请检查安装包中的资源文件和显卡驱动。";
                string text = header + "\n\n" + error.Message;
                if (!string.IsNullOrEmpty(log)) text += "\n\n详细错误日志已保存至：\n" + log;
                MessageBox.Show(text, "下班了，捞人！", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                SteamPlatform.Shutdown();
            }
        }
    }
}
