using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Newtonsoft.Json;

namespace RDP_Portal {
    public class Config {

        private static Config? _instance;
        public static string filename = "config.json";
        public static string rdpDir = "rdp-files";
        
        public static Config GetConfig() {
            if (!File.Exists(filename)) {
                File.AppendAllText(filename, "{}");
            }

            if (!Directory.Exists(rdpDir)) {
                Directory.CreateDirectory(rdpDir);
            }

            var json = File.ReadAllText(filename);
            
            _instance = JsonConvert.DeserializeObject<Config>(json);

            if (_instance == null) {
                throw new Exception("Cannot read config.json");
            }
            
            if (_instance.Profiles == null) {
                _instance.Profiles = new BindingList<Profile>();
                _instance.Save();
            }

            return _instance;
        }

        public BindingList<Profile> Profiles { get; set; }

        public bool KeepOpening { get; set; } = true;

        /**
         * Display mode of newly created profiles
         */
        public bool DefaultFullscreen { get; set; } = true;

        /**
         * "auto" (Windows display language), "en" or "zh-CN"
         */
        public string Language { get; set; } = Strings.Auto;

        public void Save() {
            var json = JsonConvert.SerializeObject(this, Formatting.Indented);
            File.WriteAllText(filename, json);
        }
    }
}
