using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace RDP_Portal {
	public partial class AboutWindow : Window {
		public AboutWindow() {
			InitializeComponent();

			labelName.Text = Strings.AboutVersion(GetVersion());
		}

		// https://stackoverflow.com/questions/909555/how-can-i-get-the-assembly-file-version
		// Assembly.Location is empty inside a single-file app, so ask for the
		// path of the running executable.
		private static string GetVersion() {
			var path = Environment.ProcessPath ?? AppDomain.CurrentDomain.BaseDirectory;

			return FileVersionInfo.GetVersionInfo(path).FileVersion ?? "";
		}

		private void buttonOK_Click(object sender, RoutedEventArgs e) {
			Close();
		}

		private void linkLabel1_RequestNavigate(object sender, RequestNavigateEventArgs e) {
			Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) {
				UseShellExecute = true,
			});

			e.Handled = true;
		}
	}
}
