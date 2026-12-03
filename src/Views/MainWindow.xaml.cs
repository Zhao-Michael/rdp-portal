using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RDP_Portal
{
    public partial class MainWindow : Window
    {

        private Config _config;
        private bool _editMode = false;
        private Profile? selectedProfile = null;

        /**
		 * The list entries, ToString() is what the ComboBox shows
		 */
        private class ResolutionOption
        {
            public int Width;
            public int Height;

            public override string ToString()
            {
                return Width + " x " + Height;
            }
        }

        private static readonly (int width, int height)[] PresetResolutions = {
            (800, 600), (1024, 768), (1280, 720), (1280, 1024), (1366, 768),
            (1440, 900), (1600, 900), (1680, 1050), (1920, 1080), (1920, 1200),
            (2560, 1080), (2560, 1440), (3840, 2160),
        };

        private readonly ObservableCollection<ResolutionOption> _resolutionOptions = new ObservableCollection<ResolutionOption>();

        /**
		 * config.json "Language" values shown in the combo box
		 */
        private class LanguageOption
        {
            public string Value = "";
            public string Display = "";

            public override string ToString()
            {
                return Display;
            }
        }

        private readonly ObservableCollection<LanguageOption> _languageOptions = new ObservableCollection<LanguageOption>();
        private bool _loadingLanguage = false;

        public MainWindow()
        {
            InitializeComponent();
            _config = Config.GetConfig();
        }

        private void MainWindow_Load(object sender, RoutedEventArgs e)
        {
            foreach (var preset in PresetResolutions)
            {
                _resolutionOptions.Add(new ResolutionOption { Width = preset.width, Height = preset.height });
            }

            listBox.ItemsSource = _config.Profiles;

            if (_config.Profiles.Count == 0)
            {
                AddNewProfile();
            }

            checkBoxKeepOpening.IsChecked = _config.KeepOpening;
            checkBoxDefaultFullscreen.IsChecked = _config.DefaultFullscreen;
            listBox.SelectedIndex = 0;

            SetupLanguages();
        }

        private void SetupLanguages()
        {
            _languageOptions.Clear();
            _languageOptions.Add(new LanguageOption { Value = Strings.Auto, Display = Strings.LanguageAuto });
            _languageOptions.Add(new LanguageOption { Value = Strings.English, Display = Strings.LanguageEnglish });
            _languageOptions.Add(new LanguageOption { Value = Strings.Chinese, Display = Strings.LanguageChinese });

            var option = _languageOptions.FirstOrDefault(o => o.Value == _config.Language) ?? _languageOptions[0];

            _loadingLanguage = true;
            comboBoxLanguage.ItemsSource = _languageOptions;
            comboBoxLanguage.SelectedItem = option;
            _loadingLanguage = false;
        }

        /**
		 * Which controls the user may touch right now
		 */
        public bool EditMode
        {
            get => _editMode;
            set
            {
                _editMode = value;

                buttonEdit.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                buttonSave.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                buttonCancel.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                buttonOptions.IsEnabled = !value;

                buttonConnect.IsEnabled = !value;

                textBoxName.IsEnabled = value;
                textBoxComputer.IsEnabled = value;
                textBoxUsername.IsEnabled = value;
                textBoxPassword.IsEnabled = value;
                textBoxDomain.IsEnabled = value;

                checkBoxFullscreen.IsEnabled = value;
                labelResolution.IsEnabled = value;
                UpdateResolutionEnabled();
            }
        }

        /**
		 * The resolution is only used in windowed mode
		 */
        private void UpdateResolutionEnabled()
        {
            comboBoxResolution.IsEnabled = _editMode && checkBoxFullscreen.IsChecked != true;
        }

        private void AddNewProfile()
        {
            var profile = new Profile();
            profile.JustAdded = true;
            profile.Fullscreen = _config.DefaultFullscreen;
            _config.Profiles.Add(profile);
            listBox.SelectedIndex = _config.Profiles.Count - 1;
        }

        private async void buttonMoreOptions_Click(object sender, RoutedEventArgs e)
        {
            var profile = GetSelectedProfile();

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                CreateNoWindow = false,
                UseShellExecute = false,
                FileName = "mstsc.exe",
                Arguments = "/edit " + profile.Filename,
            };

            buttonOptions.IsEnabled = false;

            try
            {
                using var exeProcess = Process.Start(startInfo) ?? throw new InvalidOperationException();

                // WPF stops painting while the UI thread waits, so stay async
                //await exeProcess.WaitForExitAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.MstscFailed(ex.Message), Strings.Error);
            }
            finally
            {
                buttonOptions.IsEnabled = !EditMode;
            }
        }


        private async void buttonConnect_Click(object sender, RoutedEventArgs e)
        {
            var profile = GetSelectedProfile();

            if (String.IsNullOrWhiteSpace(profile.Computer))
            {
                MessageBox.Show(this, Strings.InvalidConnection, Strings.Error);
                return;
            }

            profile.PrepareRdpFile();

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                CreateNoWindow = false,
                UseShellExecute = false,
                FileName = "mstsc.exe",
                Arguments = profile.Filename,
            };

            buttonConnect.IsEnabled = false;

            try
            {
                using var exeProcess = Process.Start(startInfo) ?? throw new InvalidOperationException();

                // WPF stops painting while the UI thread waits, so stay async
                await exeProcess.WaitForExitAsync();

                if (!_config.KeepOpening)
                {
                    Close();
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.MstscFailed(ex.Message), Strings.Error);
            }
            finally
            {
                buttonConnect.IsEnabled = !EditMode;
            }
        }

        private void listBox_SelectedValueChanged(object sender, RoutedEventArgs e)
        {
            SelectProfile();
        }

        private Profile GetSelectedProfile()
        {
            return (Profile)listBox.SelectedItem;
        }

        private void SelectProfile(bool force = false)
        {
            var profile = listBox.SelectedItem as Profile;

            // Avoid click empty area reset value
            if (profile == null || (profile == selectedProfile && !force))
            {
                return;
            }

            selectedProfile = profile;

            EditMode = profile.JustAdded;

            textBoxName.Text = profile.Name;
            textBoxComputer.Text = profile.Computer;
            textBoxUsername.Text = profile.Username;
            textBoxPassword.Password = profile.Password;
            textBoxDomain.Text = profile.Domain;

            SelectResolution(profile);

            // Setting IsChecked fires Checked/Unchecked, which only enables/disables
            // the resolution combo. The profile itself is updated on Save.
            checkBoxFullscreen.IsChecked = profile.Fullscreen;
            UpdateResolutionEnabled();
        }

        private void SelectResolution(Profile profile)
        {
            var option = _resolutionOptions.FirstOrDefault(o => o.Width == profile.Width && o.Height == profile.Height);

            // Keep the custom resolution of the .rdp file visible in the list
            if (option == null)
            {
                option = new ResolutionOption { Width = profile.Width, Height = profile.Height };
                _resolutionOptions.Add(option);

                // ObservableCollection has no Sort(), rebuild it in order
                var sorted = _resolutionOptions.OrderBy(o => o.Width).ThenBy(o => o.Height).ToList();
                _resolutionOptions.Clear();
                foreach (var sortedOption in sorted)
                {
                    _resolutionOptions.Add(sortedOption);
                }
            }

            comboBoxResolution.ItemsSource = _resolutionOptions;
            comboBoxResolution.SelectedItem = option;
        }

        private void buttonEdit_Click(object sender, RoutedEventArgs e)
        {
            EditMode = true;
        }

        private void buttonCancel_Click(object sender, RoutedEventArgs e)
        {
            EditMode = false;

            var profile = GetSelectedProfile();
            if (profile == null) return;
            if (profile.JustAdded && _config.Profiles.Count > 1)
            {
                DeleteProfile(profile);
            }
            else
            {
                SelectProfile(true);
            }
        }

        private void buttonNew_Click(object sender, RoutedEventArgs e)
        {
            AddNewProfile();
        }

        private void buttonDelete_Click(object sender, RoutedEventArgs e)
        {
            // show confirm dialog
            var confirmResult = MessageBox.Show(
                this,
                Strings.DeleteProfileConfirm,
                Strings.Confirm,
                MessageBoxButton.YesNo);

            // if confirm delete
            if (confirmResult == MessageBoxResult.Yes)
            {
                DeleteProfile(GetSelectedProfile());
            }
        }

        private void DeleteProfile(Profile profile)
        {
            profile.Delete();
            _config.Profiles.Remove(profile);
            _config.Save();

            if (_config.Profiles.Count == 0)
            {
                AddNewProfile();
                SelectProfile(true);
            }
        }

        private void buttonSave_Click(object sender, RoutedEventArgs e)
        {
            var profile = GetSelectedProfile();

            profile.JustAdded = false;

            profile.Name = textBoxName.Text;
            profile.Computer = textBoxComputer.Text;
            profile.Username = textBoxUsername.Text;
            profile.Password = textBoxPassword.Password;
            profile.Domain = textBoxDomain.Text;
            profile.Fullscreen = checkBoxFullscreen.IsChecked == true;

            if (comboBoxResolution.SelectedItem is ResolutionOption option)
            {
                profile.Width = option.Width;
                profile.Height = option.Height;
            }

            profile.PrepareRdpFile();

            _config.Save();
            EditMode = false;

            // The list shows the (new) name, Profile.Name raises PropertyChanged
        }

        private void checkBoxKeepOpening_CheckedChanged(object sender, RoutedEventArgs e)
        {
            _config.KeepOpening = checkBoxKeepOpening.IsChecked == true;
            _config.Save();
        }

        private void checkBoxDefaultFullscreen_CheckedChanged(object sender, RoutedEventArgs e)
        {
            _config.DefaultFullscreen = checkBoxDefaultFullscreen.IsChecked == true;
            _config.Save();
        }

        private void checkBoxFullscreen_CheckedChanged(object sender, RoutedEventArgs e)
        {
            // The profile is only updated on Save, like the other fields
            UpdateResolutionEnabled();
        }

        private void comboBoxLanguage_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_loadingLanguage || !(comboBoxLanguage.SelectedItem is LanguageOption option))
            {
                return;
            }

            if (option.Value == _config.Language)
            {
                return;
            }

            _config.Language = option.Value;
            _config.Save();

            MessageBox.Show(this, Strings.RestartRequired, Strings.Confirm);
        }

        private void listBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Connect is not available while a profile is being edited
            if (EditMode || GetSelectedProfile() == null)
            {
                return;
            }

            buttonConnect_Click(sender, e);
        }
    }
}
