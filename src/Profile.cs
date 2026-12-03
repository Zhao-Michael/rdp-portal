using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Newtonsoft.Json;

namespace RDP_Portal {
    public class Profile : INotifyPropertyChanged {

        /**
         * The ListBox item template binds to Name, so the "Save" button has to
         * push the new name into the list.
         */
        public event PropertyChangedEventHandler? PropertyChanged;

        /**
         * mstsc.exe "screen mode id" values
         * 1 = connect in a window of desktopwidth x desktopheight
         * 2 = connect full screen, using the client (local) resolution
         */
        public const int ScreenModeWindow = 1;
        public const int ScreenModeFullscreen = 2;

        public const int DefaultWidth = 1280;
        public const int DefaultHeight = 720;

        private string _name = "";

        public string Name {
            get {
                if (_name == "") {
                    return Strings.NewProfile;
                }
                return _name;
            }
            set {
                if (_name == value) {
                    return;
                }
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public string Filename { get; set; } = "";
        public string Computer { get; set; }
        public string Username { get; set; }

        /**
         * Display settings, written to the .rdp file on every PrepareRdpFile()
         */
        public int ScreenMode { get; set; } = ScreenModeFullscreen;
        public int Width { get; set; } = DefaultWidth;
        public int Height { get; set; } = DefaultHeight;

        [JsonIgnore]
        public bool Fullscreen {
            get => ScreenMode == ScreenModeFullscreen;
            set => ScreenMode = value ? ScreenModeFullscreen : ScreenModeWindow;
        }

        /**
         * Encrypted Password used by mstsc.exe
         */
        public string GetRDPEncryptedPassword() {
            var mstscpw = new Mstscpw();
            return mstscpw.encryptpw(this.Password);
        }

        /**
         * EncryptedPassword in config.json
         */
        public string EncryptedPassword { get; set; } = "";

        [JsonIgnore]
        public string Password {
            get {
                if (EncryptedPassword == "") {
                    return EncryptedPassword;
                }
                return EncryptedPassword.Decrypt();
            }
            set => EncryptedPassword = value.Encrypt();
        }

        public string Domain { get; set; }

        public void PrepareRdpFile() {
            var justCreated = false;

            if (Filename == null || Filename == "") {
                String name;
                while (true) {
                    name = Config.rdpDir + "\\" + StringUtil.GenerateName(8) + ".rdp";
                    if (!File.Exists(name)) {
                        var file = File.Create(name);
                        file.Close();
                        justCreated = true;
                        break;
                    }
                }
                Filename = name;
            }

            if (!File.Exists(Filename)) {
                var file = File.Create(Filename);
                file.Close();
                justCreated = true;
            }

            var lines = File.ReadAllLines(Filename);

            // Keys owned by this class, always rewritten below
            var removeList = new [] {
                "full address:",
                "username:",
                "password",
                "domain:",
                "winposstr",
                "screen mode id",
                "desktopwidth",
                "desktopheight",
                "use multimon",
                "span",
            };

            var result = new List<string>();

            var fullscreen = Fullscreen;

            var width = Width > 0 ? Width : DefaultWidth;
            var height = Height > 0 ? Height : DefaultHeight;

            foreach (var line in lines) {
                var ok = true;

                foreach (var startKeyword in removeList) {
                    if (line.StartsWith(startKeyword)) {
                        ok = false;
                        break;
                    }
                }

                // In fullscreen mode the resolution of the .rdp file is not
                // meaningful, so keep it as the last known window size.
                // This also migrates profiles created before the resolution
                // became configurable.
                if (fullscreen) {
                    width = ReadInt(line, "desktopwidth:i:", width);
                    height = ReadInt(line, "desktopheight:i:", height);
                }

                if (ok) {
                    result.Add(line);
                }
            }

            Width = width;
            Height = height;

            if (!string.IsNullOrEmpty(Computer)) {
                result.Add("full address:s:" + Computer);
            }

            if (!string.IsNullOrEmpty(Username)) {
                result.Add("username:s:" + Username);
            }

            if (!string.IsNullOrEmpty(Password)) {
                result.Add("password 51:b:" + GetRDPEncryptedPassword());
            }

            if (!string.IsNullOrEmpty(Domain)) {
                result.Add("domain:s:" + Domain);
            }

            var resolution = PrimaryScreenSize();

            if (fullscreen) {
                // 0,3 = maximized, the client resolution is used by mstsc.exe
                result.Add("screen mode id:i:" + ScreenModeFullscreen);
                result.Add("winposstr:s:0,3,0,0," + resolution.width + "," + resolution.height);
            } else {
                // Reset the start position, centered on the primary screen
                var xBuffer = 10;
                var yBuffer = 25;

                var left = resolution.width / 2 - width / 2 - xBuffer;
                var top = resolution.height / 2 - height / 2 - yBuffer;
                var right = resolution.width / 2 + width / 2 + xBuffer;
                var bottom = resolution.height / 2 + height / 2 + yBuffer;

                result.Add("screen mode id:i:" + ScreenModeWindow);
                result.Add("desktopwidth:i:" + width);
                result.Add("desktopheight:i:" + height);
                result.Add($"winposstr:s:0,1,{left},{top},{right},{bottom}");
            }

            result.Add("use multimon:i:0");
            result.Add("span i:i:0");

            if (justCreated) {
                result.Add("authentication level:i:0");
                result.Add("prompt for credentials:i:0");
                result.Add("promptcredentialonce:i:0");
            }

            var writer = new StreamWriter(Filename, false);

            foreach (var line in result) {
                writer.WriteLine(line);
            }

            writer.Close();
        }

        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        /**
         * Size of the primary screen in physical pixels.
         *
         * mstsc.exe wants pixels, while the WPF SystemParameters.PrimaryScreenWidth
         * reports device independent units, so ask user32 like the WinForms
         * Screen.PrimaryScreen.Bounds used to.
         */
        private static (int width, int height) PrimaryScreenSize() {
            var width = GetSystemMetrics(SM_CXSCREEN);
            var height = GetSystemMetrics(SM_CYSCREEN);

            return (width > 0 ? width : DefaultWidth, height > 0 ? height : DefaultHeight);
        }

        private static int ReadInt(string line, string prefix, int fallback) {            if (!line.StartsWith(prefix)) {
                return fallback;
            }

            var value = line.Replace(prefix, "").Trim();
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && result > 0) {
                return result;
            }

            return fallback;
        }

        [JsonIgnore] public bool JustAdded { get; set; } = false;

        public void Delete() {
            try {
                File.Delete(Filename);
            } catch (Exception ex) {

            }
        }
    }
}
