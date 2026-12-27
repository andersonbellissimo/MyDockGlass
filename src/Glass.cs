using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MyDockGlass
{
    // Vidro do Dock: o papel de parede desfocado e escurecido, alinhado com a posicao do Dock na tela.
    public class Glass
    {
        public ImageBrush Brush; DateTime stamp; string from;

        static string Source()
        {
            string t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if (File.Exists(t)) return t;
            string w = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "") as string;
            return !string.IsNullOrEmpty(w) && File.Exists(w) ? w : "";
        }

        // Devolve true quando o papel de parede mudou.
        public bool Refresh(double aspect)
        {
            string f = Source(); DateTime s = f.Length > 0 ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue;
            if (f == from && s == stamp) return false;
            from = f; stamp = s; Brush = null;
            if (f.Length == 0) return true;
            try
            {
                BitmapImage img = new BitmapImage();
                using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(f)))
                { img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.DecodePixelWidth = 480; img.StreamSource = ms; img.EndInit(); }
                FormatConvertedBitmap c = new FormatConvertedBitmap(img, PixelFormats.Bgr32, null, 0);
                int w = c.PixelWidth, h = c.PixelHeight, cw = w, ch = (int)Math.Round(w / aspect);
                if (ch > h) { ch = h; cw = Math.Min(w, (int)Math.Round(h * aspect)); } // mesmo corte do modo "Preencher"
                byte[] px = new byte[cw * ch * 4];
                new CroppedBitmap(c, new Int32Rect((w - cw) / 2, (h - ch) / 2, cw, ch)).CopyPixels(px, cw * 4, 0);
                for (int i = 0; i < 3; i++) { Box(px, cw, ch, 9, 4, cw * 4); Box(px, ch, cw, 9, cw * 4, 4); }
                for (int i = 0; i < px.Length; i += 4)
                {
                    double g = px[i] * .11 + px[i + 1] * .59 + px[i + 2] * .30;
                    for (int k = 0; k < 3; k++) px[i + k] = (byte)Math.Max(0, Math.Min(255, (g + (px[i + k] - g) * 1.45) * .58 + 26));
                }
                BitmapSource r = BitmapSource.Create(cw, ch, 96, 96, PixelFormats.Bgr32, null, px, cw * 4); r.Freeze();
                Brush = new ImageBrush(r) { Stretch = Stretch.Fill };
            }
            catch (Exception ex) { Program.Log(ex); }
            return true;
        }

        // Media movel em uma direcao; tres passadas ficam muito perto de um desfoque gaussiano.
        static void Box(byte[] px, int len, int lines, int r, int step, int next)
        {
            byte[] o = new byte[len];
            for (int l = 0; l < lines; l++)
                for (int k = 0; k < 3; k++)
                {
                    int b = l * next + k, sum = 0;
                    for (int i = -r; i <= r; i++) sum += px[b + Math.Max(0, Math.Min(len - 1, i)) * step];
                    for (int i = 0; i < len; i++)
                    {
                        o[i] = (byte)(sum / (2 * r + 1));
                        sum += px[b + Math.Min(len - 1, i + r + 1) * step] - px[b + Math.Max(0, i - r) * step];
                    }
                    for (int i = 0; i < len; i++) px[b + i * step] = o[i];
                }
        }
    }
}
