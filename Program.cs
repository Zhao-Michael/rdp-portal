using System;
using System.Windows;

namespace RDP_Portal {
    static class Program {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main() {
            // The language must be set before the first window is created, the
            // XAML files read Strings.* while they are parsed.
            Strings.ApplyLanguage(Config.GetConfig().Language);

            // WPF needs no high DPI / default font setup: the DPI awareness comes
            // from app.manifest (PerMonitorV2) and the windows use Segoe UI.
            var app = new Application();

            app.Run(new MainWindow());
        }
    }
}
