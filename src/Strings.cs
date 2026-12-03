using System;
using System.Globalization;
using System.Resources;
using System.Threading;

namespace RDP_Portal {
    /**
     * All user visible texts live in Properties/Strings.resx (English) and
     * Properties/Strings.zh-CN.resx (Simplified Chinese).
     *
     * The language is chosen once, before any form is created:
     * "auto" follows the Windows display language.
     */
    internal static class Strings {
        public const string Auto = "auto";
        public const string English = "en";
        public const string Chinese = "zh-CN";

        // the logical name of Properties/Strings.resx (RootNamespace + folder)
        private static readonly ResourceManager Manager =
            new ResourceManager("RDP_Portal.Properties.Strings", typeof(Strings).Assembly);

        private static string Get(string key) {
            return Manager.GetString(key) ?? key;
        }

        private static string Format(string key, params object[] args) {
            return string.Format(Get(key), args);
        }

        // Connection group
        public static string Connection => Get(nameof(Connection));
        public static string Computer => Get(nameof(Computer));
        public static string UserName => Get(nameof(UserName));
        public static string Password => Get(nameof(Password));
        public static string Domain => Get(nameof(Domain));

        // Display
        public static string Fullscreen => Get(nameof(Fullscreen));
        public static string Resolution => Get(nameof(Resolution));
        public static string UseFullscreenNew => Get(nameof(UseFullscreenNew));

        // Buttons and boxes
        public static string New => Get(nameof(New));
        public static string Delete => Get(nameof(Delete));
        public static string Edit => Get(nameof(Edit));
        public static string Save => Get(nameof(Save));
        public static string Cancel => Get(nameof(Cancel));
        public static string Options => Get(nameof(Options));
        public static string Connect => Get(nameof(Connect));
        public static string About => Get(nameof(About));
        public static string OK => Get(nameof(OK));
        public static string KeepOpening => Get(nameof(KeepOpening));
        public static string Language => Get(nameof(Language));
        public static string LanguageAuto => Get(nameof(LanguageAuto));
        public static string LanguageEnglish => Get(nameof(LanguageEnglish));
        public static string LanguageChinese => Get(nameof(LanguageChinese));

        // About box
        public static string ByLouisLam => Get(nameof(ByLouisLam));
        public static string AboutVersion(string version) => Format("AboutVersionFormat", version);

        // Messages
        public static string NewProfile => Get(nameof(NewProfile));
        public static string Confirm => Get(nameof(Confirm));
        public static string Error => Get(nameof(Error));
        public static string DeleteProfileConfirm => Get(nameof(DeleteProfileConfirm));
        public static string InvalidConnection => Get(nameof(InvalidConnection));
        public static string MstscFailed(string error) => Format("MstscFailedFormat", error);
        public static string RestartRequired => Get(nameof(RestartRequired));

        /**
         * "auto" keeps the Windows display language, "en" and "zh-CN" force one.
         * Must be called before the first form is created.
         */
        public static void ApplyLanguage(string setting) {
            var name = setting switch {
                English => "en-US",
                Chinese => "zh-CN",
                _ => CultureInfo.CurrentUICulture.Name,
            };

            CultureInfo culture;
            try {
                culture = CultureInfo.GetCultureInfo(name);
            } catch (Exception) {
                culture = CultureInfo.GetCultureInfo("en-US");
            }

            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
        }

        /**
         * The culture name stored in config.json
         */
        public static string ResolveName(string setting) {
            return setting switch {
                English => "en-US",
                Chinese => "zh-CN",
                _ => CultureInfo.CurrentUICulture.Name,
            };
        }
    }
}
