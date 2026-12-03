using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RDP_Portal {
    public partial class MainForm : Form {

        private Config _config;
        private bool _editMode = false;
        private Profile selectedProfile = null;

        private class ResolutionOption {
            public int Width;
            public int Height;

            public override string ToString() {
                return Width + " x " + Height;
            }
        }

        private static readonly (int width, int height)[] PresetResolutions = {
            (800, 600), (1024, 768), (1280, 720), (1280, 1024), (1366, 768),
            (1440, 900), (1600, 900), (1680, 1050), (1920, 1080), (1920, 1200),
            (2560, 1080), (2560, 1440), (3840, 2160),
        };

        private readonly List<ResolutionOption> _resolutionOptions = new List<ResolutionOption>();

        /**
         * config.json "Language" values shown in the combo box
         */
        private class LanguageOption {
            public string Value;
            public string Display;

            public override string ToString() {
                return Display;
            }
        }

        private readonly List<LanguageOption> _languageOptions = new List<LanguageOption>();
        private bool _loadingLanguage = false;

        public MainForm() {
            InitializeComponent();
            _config = Config.GetConfig();
        }
        
        private void MainForm_Load(object sender, EventArgs e) {
            foreach (var preset in PresetResolutions) {
                _resolutionOptions.Add(new ResolutionOption { Width = preset.width, Height = preset.height });
            }

            listBox.DataSource = _config.Profiles;

            if (_config.Profiles.Count == 0) {
                AddNewProfile();
            }

            checkBoxKeepOpening.Checked = _config.KeepOpening;
            checkBoxDefaultFullscreen.Checked = _config.DefaultFullscreen;

            SetupLanguages();
        }

        private void SetupLanguages() {
            _languageOptions.Clear();
            _languageOptions.Add(new LanguageOption { Value = Strings.Auto, Display = Strings.LanguageAuto });
            _languageOptions.Add(new LanguageOption { Value = Strings.English, Display = Strings.LanguageEnglish });
            _languageOptions.Add(new LanguageOption { Value = Strings.Chinese, Display = Strings.LanguageChinese });

            var option = _languageOptions.Find(o => o.Value == _config.Language) ?? _languageOptions[0];

            _loadingLanguage = true;
            comboBoxLanguage.DataSource = null;
            comboBoxLanguage.DataSource = _languageOptions;
            comboBoxLanguage.SelectedItem = option;
            _loadingLanguage = false;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool EditMode {
            get => _editMode;
            set {
                _editMode = value;

                buttonEdit.Visible = !value;
                buttonSave.Visible = value;
                buttonCancel.Visible = value;
                buttonOptions.Enabled = !value;

                buttonConnect.Enabled = !value;

                textBoxName.Enabled = value;
                textBoxComputer.Enabled = value;
                textBoxUsername.Enabled = value;
                textBoxPassword.Enabled = value;
                textBoxDomain.Enabled = value;

                checkBoxFullscreen.Enabled = value;
                labelResolution.Enabled = value;
                UpdateResolutionEnabled();
            }
        }

        /**
         * The resolution is only used in windowed mode
         */
        private void UpdateResolutionEnabled() {
            comboBoxResolution.Enabled = _editMode && !checkBoxFullscreen.Checked;
        }

        private void AddNewProfile() {
            var profile = new Profile();
            profile.JustAdded = true;
            profile.Fullscreen = _config.DefaultFullscreen;
            _config.Profiles.Add(profile);
            listBox.SelectedIndex = _config.Profiles.Count - 1;
        }

        private void buttonMoreOptions_Click(object sender, EventArgs e) {
            ProcessStartInfo startInfo = new ProcessStartInfo {
                CreateNoWindow = false,
                UseShellExecute = false,
                FileName = "mstsc.exe",
                Arguments = "/edit " + GetSelectedProfile().Filename,
            };

            try {
                var exeProcess = Process.Start(startInfo) ?? throw new InvalidOperationException();
                exeProcess.WaitForExit();
            } catch (Exception ex) {
                MessageBox.Show(Strings.MstscFailed(ex.Message), Strings.Error);
            }
        }


        private void buttonConnect_Click(object sender, EventArgs e) {
            var profile = GetSelectedProfile();

            if (String.IsNullOrWhiteSpace(profile.Computer) || String.IsNullOrWhiteSpace(profile.Computer)) {
                MessageBox.Show(Strings.InvalidConnection, Strings.Error);
                return;
            }

            profile.PrepareRdpFile();

            ProcessStartInfo startInfo = new ProcessStartInfo {
                CreateNoWindow = false,
                UseShellExecute = false,
                FileName = "mstsc.exe",
                Arguments = profile.Filename,
            };

            try {
                var exeProcess = Process.Start(startInfo) ?? throw new InvalidOperationException();
                exeProcess.WaitForExit();

                if (!_config.KeepOpening) {
                    this.Close();
                }

            } catch (Exception ex) {
                MessageBox.Show(Strings.MstscFailed(ex.Message), Strings.Error);
            }
        }

        private void listBox_SelectedValueChanged(object sender, EventArgs e) {
            SelectProfile();
        }

        private Profile GetSelectedProfile() {
            return (Profile) listBox.SelectedItem;
        }

        private void SelectProfile(bool force = false) {
            var profile = (Profile) listBox.SelectedItem;

            // Avoid click empty area reset value
            if (profile == selectedProfile && !force) {
                return;
            }

            selectedProfile = profile;

            EditMode = profile.JustAdded;

            textBoxName.Text = profile.Name ;
            textBoxComputer.Text = profile.Computer;
            textBoxUsername.Text = profile.Username ;
            textBoxPassword.Text = profile.Password;
            textBoxDomain.Text = profile.Domain;

            SelectResolution(profile);

            // Setting Checked fires CheckedChanged, which only enables/disables
            // the resolution combo. The profile itself is updated on Save.
            checkBoxFullscreen.Checked = profile.Fullscreen;
            UpdateResolutionEnabled();
        }

        private void SelectResolution(Profile profile) {
            var option = _resolutionOptions.Find(o => o.Width == profile.Width && o.Height == profile.Height);

            // Keep the custom resolution of the .rdp file visible in the list
            if (option == null) {
                option = new ResolutionOption { Width = profile.Width, Height = profile.Height };
                _resolutionOptions.Add(option);
                _resolutionOptions.Sort((a, b) => {
                    if (a.Width != b.Width) {
                        return a.Width.CompareTo(b.Width);
                    }
                    return a.Height.CompareTo(b.Height);
                });
            }

            comboBoxResolution.DataSource = null;
            comboBoxResolution.DataSource = _resolutionOptions;
            comboBoxResolution.SelectedItem = option;
        }

        private void buttonEdit_Click(object sender, EventArgs e) {
            EditMode = true;
        }

        private void buttonCancel_Click(object sender, EventArgs e) {
            EditMode = false;

            var profile = GetSelectedProfile();

            if (profile.JustAdded && _config.Profiles.Count > 1) {
                buttonDelete_Click(null, null);
            } else {
                SelectProfile(true);
            }
        }

        private void buttonNew_Click(object sender, EventArgs e) {
            AddNewProfile();
        }

        private void buttonDelete_Click(object sender, EventArgs e) {
            // show confirm dialog
            var confirmResult = MessageBox.Show(
                Strings.DeleteProfileConfirm,
                Strings.Confirm,
                MessageBoxButtons.YesNo);

            // if confirm delete
            if (confirmResult == DialogResult.Yes) {
                var selectedItems = (Profile) listBox.SelectedItem;
                selectedItems.Delete();
                _config.Profiles.Remove(selectedItems);
                _config.Save();

                if (_config.Profiles.Count == 0) {
                    AddNewProfile();
                    SelectProfile(true);
                }
            }
        }

        private void buttonSave_Click(object sender, EventArgs e) {
            var profile = (Profile) listBox.SelectedItem;

            profile.JustAdded = false;

            profile.Name = textBoxName.Text;
            profile.Computer = textBoxComputer.Text;
            profile.Username = textBoxUsername.Text;
            profile.Password = textBoxPassword.Text;
            profile.Domain = textBoxDomain.Text;
            profile.Fullscreen = checkBoxFullscreen.Checked;

            if (comboBoxResolution.SelectedItem is ResolutionOption option) {
                profile.Width = option.Width;
                profile.Height = option.Height;
            }

            profile.PrepareRdpFile();

            _config.Save();
            EditMode = false;

            // Refresh the list
            listBox.DisplayMember = null;
            listBox.DisplayMember = "Name";
        }

        private void checkBoxKeepOpening_CheckedChanged(object sender, EventArgs e) {
            _config.KeepOpening = checkBoxKeepOpening.Checked;
            _config.Save();
        }

        private void checkBoxDefaultFullscreen_CheckedChanged(object sender, EventArgs e) {
            _config.DefaultFullscreen = checkBoxDefaultFullscreen.Checked;
            _config.Save();
        }

        private void checkBoxFullscreen_CheckedChanged(object sender, EventArgs e) {
            // The profile is only updated on Save, like the other fields
            UpdateResolutionEnabled();
        }

        private void comboBoxLanguage_SelectedIndexChanged(object sender, EventArgs e) {
            if (_loadingLanguage || !(comboBoxLanguage.SelectedItem is LanguageOption option)) {
                return;
            }

            if (option.Value == _config.Language) {
                return;
            }

            _config.Language = option.Value;
            _config.Save();

            MessageBox.Show(Strings.RestartRequired, Strings.Confirm);
        }

        private void buttonAbout_Click(object sender, EventArgs e) {
            About about = new About();
            about.ShowDialog(this);
        }

        private void listBox_MouseDoubleClick(object sender, MouseEventArgs e) {
            buttonConnect_Click(sender, e);
        }

        /**
         * From https://stackoverflow.com/questions/8333282/how-can-i-include-icons-in-my-listbox
         */
        private void listBox_DrawItem(object sender, DrawItemEventArgs e) {
            if (e.Index == -1)
                return;

            e.DrawBackground();
            Brush myBrush = Brushes.Black;


            var iconWidth = listBox.ItemHeight;
            var iconMargin = 4;
            var textMargin = (iconWidth - 18) / 2;
            var rect = new Rectangle(e.Bounds.X + iconMargin, e.Bounds.Y, iconWidth, iconWidth);
            //assuming the icon is already added to project resources

            e.Graphics.DrawIcon(rdp_portal.Resources.Icon, rect);

            var profile = (Profile)listBox.Items[e.Index];

            e.Graphics.DrawString(
                profile.Name,
                e.Font,
                myBrush,
                new Rectangle(e.Bounds.X + iconMargin * 2 + iconWidth, e.Bounds.Y + textMargin, e.Bounds.Width, e.Bounds.Height),
                StringFormat.GenericDefault
            );

            // If the ListBox has focus, draw a focus rectangle around the selected item.
            e.DrawFocusRectangle();
        }

    }
}
