using System;
using System.Diagnostics;
using System.IO;

class MinecraftPackStudioApp {
    [STAThread]
    static void Main(string[] args) {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string htmlPath = Path.Combine(baseDir, "index.html");

        if (!File.Exists(htmlPath)) {
            return;
        }

        string fileUri = "file:///" + htmlPath.Replace('\\', '/');

        // کاندیداهای مرورگر برای اجرای حالت اپلیکیشن مستقل (App Mode)
        string edgePath = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
        string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        string userChrome = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Google\Chrome\Application\chrome.exe"
        );

        string browserExe = null;
        if (File.Exists(edgePath)) browserExe = edgePath;
        else if (File.Exists(chromePath)) browserExe = chromePath;
        else if (File.Exists(userChrome)) browserExe = userChrome;

        if (browserExe != null) {
            try {
                ProcessStartInfo psi = new ProcessStartInfo {
                    FileName = browserExe,
                    Arguments = string.Format("--app=\"{0}\" --window-size=1360,900", fileUri),
                    UseShellExecute = true
                };
                Process.Start(psi);
                return;
            } catch { }
        }

        // در صورت در دسترس نبودن مرورگرهای فوق، اجرای مستقیم با مرورگر پیش‌فرض سیستم
        try {
            Process.Start(new ProcessStartInfo {
                FileName = fileUri,
                UseShellExecute = true
            });
        } catch { }
    }
}
