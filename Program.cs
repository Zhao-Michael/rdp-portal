using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RDP_Portal {
    static class Program {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main() {
            // The language must be set before the first form is created, the
            // designer files read Strings.* while InitializeComponent() runs.
            Strings.ApplyLanguage(Config.GetConfig().Language);

            // The .NET Framework build had dpiAware/dpiAwareness in app.manifest;
            // the WinForms SDK of .NET 10 wants this API call instead.
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

            // .NET Core 3.0+ switched the default WinForms font to "Segoe UI 9pt",
            // which would rescale this designer file (AutoScaleDimensions 8F,16F).
            // Keep the font of the .NET Framework build so the layout stays identical.
            Application.SetDefaultFont(new System.Drawing.Font("Microsoft Sans Serif", 8.25f));

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}