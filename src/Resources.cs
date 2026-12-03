using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace rdp_portal {
    /**
     * Replaces the old Properties/Resources.resx, which stored the pictures as
     * ResXFileRef and the icons as BinaryFormatter payloads (.NET Framework only).
     *
     * Each resource is loaded once and kept alive, so the ListBox painting
     * does not create a new Icon on every row.
     */
    internal static class Resources {
        private const string Prefix = "rdp_portal.Resources.";

        private static byte[] Read(string name) {
            var asm = typeof(Resources).Assembly;
            using var stream = asm.GetManifestResourceStream(Prefix + name)
                               ?? throw new FileNotFoundException("Embedded resource not found: " + Prefix + name);

            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        /**
         * GDI+ keeps reading from the stream, so the MemoryStream is kept alive
         */
        private static readonly MemoryStream BannerStream = new MemoryStream(Read("banner.png"));

        public static Icon Icon { get; } = new Icon(new MemoryStream(Read("icon.ico")));

        public static Image Banner { get; } = Image.FromStream(BannerStream);
    }
}
