// Draws the JupJup app icon (design "F1": flat #5B6CFF tile, white chevron into a basket) and writes app.ico.
// Build/run: powershell -File tools/make-icon.ps1
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class MakeIcon {
    private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };

    private static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

    private static byte[] Render(int size) {
        bool tiny = size <= 20;
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) {
            dc.PushTransform(new ScaleTransform(size / 64.0, size / 64.0));
            // Flat (design F1): one solid colour, white glyph, no gradient or gloss, so it sits with modern flat icons.
            // The chevron + basket group is centred vertically on the tile (it used to sit high).
            var accent = new SolidColorBrush(C("#5B6CFF"));
            if (tiny) dc.DrawRoundedRectangle(accent, null, new Rect(0, 0, 64, 64), 11, 11);   // fill the cell at 16-20 px
            else dc.DrawRoundedRectangle(accent, null, new Rect(4, 4, 56, 56), 12, 12);
            var white = new Pen(Brushes.White, tiny ? 9 : 6.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(null, white, Geometry.Parse(tiny ? "M20 13.5 L32 24.5 L44 13.5" : "M23 16 L32 25 L41 16"));
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse(tiny
                ? "M8 30h48l-4.4 19.5A7 7 0 0 1 44.8 55H19.2a7 7 0 0 1-6.8-5.5z"
                : "M12 32h40l-3.8 15.6A6 6 0 0 1 42.4 52H21.6a6 6 0 0 1-5.8-4.4z"));
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(v);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using (var ms = new MemoryStream()) { enc.Save(ms); return ms.ToArray(); }
    }

    [STAThread]
    private static int Main(string[] args) {
        string ico = args[0], previewDir = args.Length > 1 ? args[1] : null;
        var images = new List<byte[]>();
        foreach (int s in Sizes) {
            var png = Render(s);
            images.Add(png);
            if (previewDir != null) { Directory.CreateDirectory(previewDir); File.WriteAllBytes(Path.Combine(previewDir, "icon-" + s + ".png"), png); }
        }
        using (var w = new BinaryWriter(File.Create(ico))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)Sizes.Length);
            int offset = 6 + 16 * Sizes.Length;
            for (int i = 0; i < Sizes.Length; i++) {
                w.Write((byte)(Sizes[i] >= 256 ? 0 : Sizes[i])); w.Write((byte)(Sizes[i] >= 256 ? 0 : Sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (var img in images) w.Write(img);
        }
        Console.WriteLine("wrote " + ico + " (" + Sizes.Length + " sizes)");
        return 0;
    }
}
