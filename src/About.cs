using System;
using System.Drawing;
using System.Windows.Forms;

namespace RDP_Portal {
    public partial class About : Form {
        public About() {
            InitializeComponent();
        }

        private void About_Load(object sender, EventArgs e) {

            Location = new Point(Owner.Location.X + Owner.Width / 2 - ClientSize.Width / 2,
                Owner.Location.Y + Owner.Height / 2 - ClientSize.Height / 2);

            // https://stackoverflow.com/questions/909555/how-can-i-get-the-assembly-file-version
            // Assembly.Location is empty inside a single-file app, so ask for the
            // path of the running executable.
            var path = Environment.ProcessPath ?? Application.StartupPath;
            System.Diagnostics.FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
            string version = fvi.FileVersion;

            labelName.Text = Strings.AboutVersion(version);
        }

        private void buttonOK_Click(object sender, EventArgs e) {
            this.Close();
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            // .NET Core needs UseShellExecute = true to hand a URL over to the browser
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(((LinkLabel)sender).Text) {
                UseShellExecute = true,
            });
        }
    }
}
