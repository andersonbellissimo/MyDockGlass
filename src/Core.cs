using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MyDockGlass
{
    // ------------------------------------------------------------------ Win32
    [StructLayout(LayoutKind.Sequential)] public struct RECT
    {
        public int L, T, R, B;
        public int W { get { return R - L; } }
        public int H { get { return B - T; } }
    }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cb; public RECT Mon, Work; public int Flags; }
    [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int cb; public IntPtr hWnd; public uint msg; public uint edge; public RECT rc; public IntPtr lParam; }
    [StructLayout(LayoutKind.Sequential)] public struct ACCENT { public int State, Flags; public uint Color; public int Anim; }
    [StructLayout(LayoutKind.Sequential)] public struct WCADATA { public int Attr; public IntPtr Data; public int Size; }
    [StructLayout(LayoutKind.Sequential)] public struct PKEY { public Guid fmt; public uint pid; public PKEY(string g, uint p) { fmt = new Guid(g); pid = p; } }
    [StructLayout(LayoutKind.Sequential)] public struct PROPVARIANT { public ushort vt, r1, r2, r3; public IntPtr p, p2; }
    [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int Type, W, H, Stride; public ushort Planes, Bpp; public IntPtr Bits; }
    [StructLayout(LayoutKind.Sequential)] public struct BMIH { public int Size, W, H; public ushort Planes, Bpp; public uint Comp, SizeImg; public int X, Y; public uint Used, Imp; }
    [StructLayout(LayoutKind.Sequential)] public struct THUMBPROPS
    {
        public int Flags; public RECT Dest, Src; public byte Opacity;
        [MarshalAs(UnmanagedType.Bool)] public bool Visible;
        [MarshalAs(UnmanagedType.Bool)] public bool ClientOnly;
    }
    [StructLayout(LayoutKind.Sequential)] public struct SHQUERYRBINFO { public int cb; public long Size, Items; }
    [StructLayout(LayoutKind.Sequential)] public class MEMSTATUS
    {
        public int Length = 64; public int Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirt, AvailVirt, AvailExt;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

    [ComImport, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItem2
    {
        void BindToHandler(IntPtr a, ref Guid b, ref Guid c, out IntPtr d);
        void GetParent(out IntPtr a);
        [PreserveSig] int GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint a, out uint b);
        void Compare(IntPtr a, uint b, out int c);
        void GetPropertyStore(int a, ref Guid b, out IntPtr c);
        void GetPropertyStoreWithCreateObject(int a, IntPtr b, ref Guid c, out IntPtr d);
        void GetPropertyStoreForKeys(IntPtr a, uint b, int c, ref Guid d, out IntPtr e);
        void GetPropertyDescriptionList(ref PKEY a, ref Guid b, out IntPtr c);
        void Update(IntPtr a);
        void GetProperty(ref PKEY a, out PROPVARIANT b);
        void GetCLSID(ref PKEY a, out Guid b);
        void GetFileTime(ref PKEY a, out long b);
        void GetInt32(ref PKEY a, out int b);
        [PreserveSig] int GetString(ref PKEY key, [MarshalAs(UnmanagedType.LPWStr)] out string val);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint n);
        [PreserveSig] int GetAt(uint i, out PKEY k);
        [PreserveSig] int GetValue(ref PKEY k, out PROPVARIANT v);
    }

    [StructLayout(LayoutKind.Sequential)] public struct BLURBEHIND { public int Flags; public int Enable; public IntPtr Rgn; public int Max; }

    public static class N
    {
        [DllImport("dwmapi")] static extern int DwmEnableBlurBehindWindow(IntPtr h, ref BLURBEHIND b);
        [DllImport("gdi32")] static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
        // Transparencia por pixel feita pela placa de video. AllowsTransparency copia a tela inteira pela CPU a cada quadro.
        public static void GpuAlpha(Window w)
        {
            IntPtr h = new WindowInteropHelper(w).Handle; HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
            BLURBEHIND b = new BLURBEHIND(); b.Flags = 3; b.Enable = 1; b.Rgn = CreateRectRgn(0, 0, -1, -1);
            DwmEnableBlurBehindWindow(h, ref b); DeleteObject(b.Rgn);
            int off = 1; DwmSetWindowAttribute(h, 3, ref off, 4); // sem a animacao padrao do Windows ao abrir
        }
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32")] public static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32", EntryPoint = "GetCursorPos")] static extern bool RealCursor(out POINT p);
        public static POINT? Fake; // usado so pelo modo de demonstracao
        public static bool GetCursorPos(out POINT p) { if (Fake.HasValue) { p = Fake.Value; return true; } return RealCursor(out p); }
        [DllImport("user32")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
        [DllImport("user32")] public static extern int SetWindowRgn(IntPtr h, IntPtr r, bool redraw);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
        [DllImport("user32")] public static extern void keybd_event(byte vk, byte sc, uint f, IntPtr e);
        [DllImport("user32")] public static extern IntPtr MonitorFromPoint(POINT p, uint f);
        [DllImport("user32")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        [DllImport("user32")] public static extern int SetWindowCompositionAttribute(IntPtr h, ref WCADATA d);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
        [DllImport("user32")] public static extern bool LockWorkStation();
        [DllImport("gdi32")] public static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
        [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr o, int n, out BITMAP b);
        [DllImport("gdi32")] public static extern int GetDIBits(IntPtr dc, IntPtr bm, uint s, uint n, byte[] bits, ref BMIH bi, uint u);
        [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("shell32")] public static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
        [DllImport("shell32", CharSet = CharSet.Unicode)] public static extern int SHCreateItemFromParsingName(string n, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [DllImport("shell32")] public static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropertyStore s);
        [DllImport("shell32", CharSet = CharSet.Unicode)] public static extern int SHQueryRecycleBin(string r, ref SHQUERYRBINFO i);
        [DllImport("shell32", CharSet = CharSet.Unicode)] public static extern int SHEmptyRecycleBin(IntPtr h, string r, uint f);
        [DllImport("ole32")] public static extern int PropVariantClear(ref PROPVARIANT v);
        [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
        [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        [DllImport("dwmapi")] public static extern int DwmRegisterThumbnail(IntPtr d, IntPtr s, out IntPtr t);
        [DllImport("dwmapi")] public static extern int DwmUnregisterThumbnail(IntPtr t);
        [DllImport("dwmapi")] public static extern int DwmQueryThumbnailSourceSize(IntPtr t, out SIZE s);
        [DllImport("dwmapi")] public static extern int DwmUpdateThumbnailProperties(IntPtr t, ref THUMBPROPS p);
        [DllImport("kernel32")] public static extern IntPtr OpenProcess(uint a, bool i, uint pid);
        [DllImport("kernel32")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);
        [DllImport("kernel32")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32")] public static extern bool GlobalMemoryStatusEx([In, Out] MEMSTATUS m);

        public static readonly IntPtr TOPMOST = new IntPtr(-1);

        // Com a grade ou um painel aberto, o Windows ainda passaria o foco para o Dock no clique: a grade fecharia e o mesmo clique a abriria de novo.
        static IntPtr KeepFocus(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) { if (msg != 0x21) return IntPtr.Zero; handled = true; return new IntPtr(3); } // WM_MOUSEACTIVATE -> MA_NOACTIVATE
        public static void MakeOverlay(Window w, bool noActivate)
        {
            IntPtr h = new WindowInteropHelper(w).Handle;
            long ex = GetWindowLongPtr(h, -20).ToInt64() | 0x80;      // TOOLWINDOW: fora do Alt+Tab
            if (noActivate) ex |= 0x08000000;                         // NOACTIVATE: nao rouba o foco
            SetWindowLongPtr(h, -20, new IntPtr(ex));
            if (noActivate) HwndSource.FromHwnd(h).AddHook(KeepFocus);
        }
        public static void Blur(IntPtr h, bool on, uint abgr)
        {
            ACCENT a = new ACCENT(); a.State = on ? 4 : 0; a.Color = abgr;
            int sz = Marshal.SizeOf(typeof(ACCENT));
            IntPtr p = Marshal.AllocHGlobal(sz);
            try
            {
                Marshal.StructureToPtr(a, p, false);
                WCADATA d = new WCADATA(); d.Attr = 19; d.Data = p; d.Size = sz;
                SetWindowCompositionAttribute(h, ref d);
            }
            finally { Marshal.FreeHGlobal(p); }
        }
        public static MONITORINFO Primary()
        {
            MONITORINFO mi = new MONITORINFO(); mi.cb = Marshal.SizeOf(typeof(MONITORINFO));
            GetMonitorInfo(MonitorFromPoint(new POINT(), 1), ref mi);
            return mi;
        }
        public static string ClassOf(IntPtr h) { StringBuilder s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
        public static string TitleOf(IntPtr h) { StringBuilder s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
        public static void Keys(params byte[] vks)
        {
            foreach (byte k in vks) keybd_event(k, 0, 0, IntPtr.Zero);
            foreach (byte k in vks.Reverse()) keybd_event(k, 0, 2, IntPtr.Zero);
        }
        public static bool IsDesktop(IntPtr h)
        {
            if (h == IntPtr.Zero) return true;
            string c = ClassOf(h);
            return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd";
        }
        public static bool IsFullscreen(IntPtr h)
        {
            if (IsDesktop(h) || !IsWindowVisible(h) || WinList.IsOurs(h)) return false;
            string c = ClassOf(h);
            if (c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow") return false; // Iniciar, Alt+Tab
            RECT r; GetWindowRect(h, out r); RECT m = Primary().Mon;
            bool covers = r.L <= m.L && r.T <= m.T && r.R >= m.R && r.B >= m.B;
            bool caption = (GetWindowLongPtr(h, -16).ToInt64() & 0xC00000) == 0xC00000;
            return covers && !(IsZoomed(h) && caption);
        }
    }

    // ------------------------------------------------------------------ Configuracao (mydockglass.ini ao lado do .exe)
    public static class Cfg
    {
        static readonly Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static List<string> Pins = new List<string>(), Folders = new List<string>(), Hidden = new List<string>();
        public static bool Fresh = true;
        public static string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mydockglass.ini");

        // Quem usava a versao antiga, com o nome DockMac, continua com os mesmos ajustes.
        public static void Migrate()
        {
            string old = Path.Combine(Path.GetDirectoryName(file), "dock.ini");
            try { if (!File.Exists(file) && File.Exists(old)) File.Copy(old, file); } catch (Exception ex) { Program.Log(ex); }
        }
        public static void Load()
        {
            Migrate();
            if (!File.Exists(file)) return;
            foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
            {
                int i = line.IndexOf('='); if (i <= 0) continue;
                string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                if (k == "pin") Pins.Add(v); else if (k == "pasta") Folders.Add(v); else if (k == "oculto") Hidden.Add(v); else map[k] = v;
            }
            Fresh = Pins.Count == 0 && !On("iniciado", false);
        }
        public static void Save()
        {
            if (ReadOnly) return;
            try
            {
                List<string> o = map.Select(k => k.Key + "=" + k.Value).ToList();
                o.AddRange(Pins.Select(p => "pin=" + p)); o.AddRange(Folders.Select(p => "pasta=" + p)); o.AddRange(Hidden.Select(p => "oculto=" + p));
                File.WriteAllLines(file, o.ToArray(), Encoding.UTF8);
            }
            catch (Exception ex) { Program.Log(ex); }
        }
        public static string Get(string k, string d) { string v; return map.TryGetValue(k, out v) ? v : d; }
        public static bool On(string k, bool d) { return Get(k, d ? "1" : "0") == "1"; }
        public static double Num(string k, double d)
        {
            double v; return double.TryParse(Get(k, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d;
        }
        public static bool ReadOnly;
        public static event Action Changed;
        public static void Notify() { if (Changed != null) Changed(); }
        public static void Set(string k, string v) { map[k] = v; Save(); Notify(); }
        // Volta ao padrao, mas mantem o idioma, os apps fixados e o estado original da barra do Windows.
        public static void Reset() { foreach (string k in map.Keys.Where(x => x != "taskbarOriginal" && x != "lang").ToList()) map.Remove(k); Save(); Notify(); }
        public static void Set(string k, bool v) { Set(k, v ? "1" : "0"); }
    }

    // ------------------------------------------------------------------ Apps e icones
    public class AppEntry { public string Id, Name, Target; public bool System; public BitmapSource Icon; }

    public static class Shell
    {
        static readonly PKEY Target = new PKEY("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25", 2);

        public static object Item(string id)
        {
            object o; Guid g = new Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93");
            if (id.StartsWith("shell:")) return SHOk(id, g);
            o = SHOk("shell:AppsFolder\\" + id, g);
            if (o == null && (File.Exists(id) || Directory.Exists(id))) o = SHOk(id, g);
            return o;
        }
        static object SHOk(string n, Guid g)
        {
            object o; return N.SHCreateItemFromParsingName(n, IntPtr.Zero, ref g, out o) == 0 ? o : null;
        }
        public static bool Exists(string id) { return Item(id) != null; }
        public static bool InAppsFolder(string id) { return SHOk("shell:AppsFolder\\" + id, new Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")) != null; }
        public static string NameOf(string id)
        {
            IShellItem2 it = Item(id) as IShellItem2; string s = null;
            if (it != null) it.GetDisplayName(0, out s);
            if (s == null) s = id;
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || s.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                string d = null;
                try { if (File.Exists(id)) d = FileVersionInfo.GetVersionInfo(id).FileDescription; } catch { }
                s = string.IsNullOrWhiteSpace(d) ? Path.GetFileNameWithoutExtension(s) : d;
            }
            return s;
        }
        public static string TargetOf(string id)
        {
            if (id == "Microsoft.Windows.Explorer") return Path.Combine(Environment.GetEnvironmentVariable("WINDIR"), "explorer.exe");
            IShellItem2 it = Item(id) as IShellItem2; string s = null; PKEY k = Target;
            if (it != null && it.GetString(ref k, out s) == 0 && !string.IsNullOrEmpty(s)) return s;
            return id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(id) ? id : "";
        }
        // Atalho que sobrou de um programa ja removido.
        public static bool Dead(string id)
        {
            if (id.StartsWith("uplay://launch/"))
            {
                string d = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs\" + id.Split((char)47)[3], "InstallDir", null) as string;
                return d == null || !Directory.Exists(d);
            }
            if (id.StartsWith("steam://rungameid/"))
                return !1.Equals(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\Apps\" + id.Split((char)47)[3], "Installed", null));
            string t = TargetOf(id);
            return t.Length > 3 && t[1] == ':' && !File.Exists(t) && !Directory.Exists(t);
        }
        public static void Launch(string id)
        {
            try
            {
                if (id.StartsWith("shell:") || InAppsFolder(id))
                    Process.Start("explorer.exe", id.StartsWith("shell:") ? id : "shell:AppsFolder\\" + id);
                else Process.Start(new ProcessStartInfo(id) { UseShellExecute = true });
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static void Launch2(string cmd)
        {
            try { Process.Start(new ProcessStartInfo(cmd) { UseShellExecute = true }); } catch (Exception ex) { Program.Log(ex); }
        }

        static readonly string[] Docs = { ".url", ".pdf", ".htm", ".html", ".chm", ".txt", ".rtf" };
        // Ferramentas internas do Windows e atalhos de console: existem, mas nao sao programas que alguem procura no dia a dia.
        static bool IsSystem(string id, string target)
        {
            string win = (Environment.GetEnvironmentVariable("WINDIR") ?? "").ToLowerInvariant() + "\\";
            if (id == "Microsoft.Windows.Explorer" || id == "Microsoft.Windows.ControlPanel") return false;
            return target.StartsWith(win) || id.StartsWith("MicrosoftWindows.") || (id.StartsWith("Microsoft.Windows.") && !id.Contains("!"));
        }

        public static List<AppEntry> AllApps()
        {
            List<AppEntry> list = new List<AppEntry>();
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            foreach (dynamic it in sh.NameSpace("shell:AppsFolder").Items())
            {
                string name = it.Name, id = it.Path; string l = id.ToLowerInvariant(), nm = name.ToLowerInvariant();
                if (l.StartsWith("http") || new[] { ".url", ".pdf", ".htm", ".html", ".chm" }.Any(e => l.EndsWith(e))) continue;
                if (nm.StartsWith("uninstall") || nm.StartsWith("desinstalar") || nm.Contains("documentation") || nm.Contains("release notes")) continue;
                if (Dead(id)) continue;
                string target = TargetOf(id), tl = target.ToLowerInvariant();
                if (Directory.Exists(target) || Docs.Any(e => tl.EndsWith(e))) continue; // pastas e documentos nao sao programas
                list.Add(new AppEntry { Id = id, Name = name, Target = target, System = IsSystem(id, tl) });
            }
            StringComparer c = StringComparer.Create(CultureInfo.CurrentCulture, true);
            return list.OrderBy(a => a.Name, c).ToList();
        }

        // Le o icone em alta resolucao, com transparencia.
        public static BitmapSource Raw(string id, int size)
        {
            IShellItemImageFactory f = Item(id) as IShellItemImageFactory;
            if (f == null) return null;
            SIZE s = new SIZE(); s.W = size; s.H = size; IntPtr hb;
            if (f.GetImage(s, 4, out hb) != 0 || hb == IntPtr.Zero) return null;
            IntPtr dc = N.GetDC(IntPtr.Zero);
            try
            {
                BITMAP bm; N.GetObject(hb, Marshal.SizeOf(typeof(BITMAP)), out bm);
                BMIH bi = new BMIH(); bi.Size = 40; bi.W = bm.W; bi.H = -bm.H; bi.Planes = 1; bi.Bpp = 32;
                byte[] px = new byte[bm.W * bm.H * 4];
                N.GetDIBits(dc, hb, 0, (uint)bm.H, px, ref bi, 0);
                bool anyA = false, straight = false;
                for (int i = 0; i < px.Length; i += 4)
                {
                    byte a = px[i + 3]; if (a != 0) anyA = true;
                    if (px[i] > a || px[i + 1] > a || px[i + 2] > a) straight = true;
                }
                if (!anyA) for (int i = 3; i < px.Length; i += 4) px[i] = 255;
                BitmapSource b = BitmapSource.Create(bm.W, bm.H, 96, 96, anyA && !straight ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, px, bm.W * 4);
                b.Freeze(); return b;
            }
            finally { N.ReleaseDC(IntPtr.Zero, dc); N.DeleteObject(hb); }
        }

        public static BitmapSource Icon(string id, bool tile)
        {
            BitmapSource r = null;
            try { r = Raw(id, 256); if (r != null && Sparse(r)) r = Raw(id, 48) ?? r; } catch (Exception ex) { Program.Log(ex); }
            return Compose(r, tile);
        }

        // Programas antigos so tem icone pequeno, que o Windows devolve perdido no meio de um quadro de 256 px.
        static bool Sparse(BitmapSource s)
        {
            FormatConvertedBitmap c = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); int w = c.PixelWidth, h = c.PixelHeight, n = 0; byte[] px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0);
            for (int i = 3; i < px.Length; i += 4) if (px[i] > 128) n++;
            return n < w * h * .08;
        }

        // Padroniza o icone: recorta sobras e coloca em um bloco arredondado.
        static BitmapSource Compose(BitmapSource src, bool tile)
        {
            const int S = 192;
            DrawingVisual dv = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.HighQuality);
            using (DrawingContext dc = dv.RenderOpen())
            {
                Rect body = new Rect(S * 0.045, S * 0.045, S * 0.91, S * 0.91);
                Geometry sq = Ui.Squircle(body);
                if (src == null)
                {
                    dc.DrawGeometry(Ui.Grad("#8E8E93", "#5A5A5F"), null, sq);
                }
                else
                {
                    FormatConvertedBitmap c = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
                    int w = c.PixelWidth, h = c.PixelHeight; byte[] px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0);
                    int x0 = w, y0 = h, x1 = -1, y1 = -1; double lum = 0; long solid = 0;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                        {
                            int i = (y * w + x) * 4; if (px[i + 3] < 24) continue;
                            if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                            if (px[i + 3] > 200) { solid++; lum += (px[i] * .11 + px[i + 1] * .59 + px[i + 2] * .30) / 255; }
                        }
                    if (x1 < x0) { x0 = y0 = 0; x1 = w - 1; y1 = h - 1; }
                    int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
                    CroppedBitmap crop = new CroppedBitmap(c, new Int32Rect(x0, y0, cw, ch));
                    double aspect = (double)cw / ch, fill = solid / (double)(cw * ch);
                    if (!tile) dc.DrawImage(crop, Fit(new Rect(S * .03, S * .03, S * .94, S * .94), aspect));
                    else if (fill > .90 && aspect > .94 && aspect < 1.06)
                    {
                        dc.PushClip(sq); dc.DrawImage(crop, body); dc.Pop();
                    }
                    else
                    {
                        bool light = solid > 0 && lum / solid > .82;
                        dc.DrawGeometry(light ? Ui.Grad("#4A4A50", "#1E1E22") : Ui.Grad("#FFFFFF", "#E4E5EA"), null, sq);
                        dc.DrawImage(crop, Fit(new Rect(S * .17, S * .17, S * .66, S * .66), aspect));
                    }
                }
                if (tile || src == null) dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), 2), sq);
            }
            return Ui.Bake(dv, S);
        }
        static Rect Fit(Rect r, double aspect)
        {
            double w = r.Width, h = r.Height;
            if (aspect > 1) h = w / aspect; else w = h * aspect;
            return new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
        }
        public static BitmapSource AppGridIcon()
        {
            const int S = 192; DrawingVisual dv = new DrawingVisual();
            string[] col = { "#FF5F57", "#FEBC2E", "#28C840", "#32ADE6", "#0A84FF", "#BF5AF2", "#FF9F0A", "#FF375F", "#64D2FF" };
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawGeometry(Ui.Grad("#F7F7FA", "#C9CBD3"), null, Ui.Squircle(new Rect(S * .045, S * .045, S * .91, S * .91)));
                for (int i = 0; i < 9; i++)
                {
                    Rect r = new Rect(S * (.21 + .205 * (i % 3)), S * (.21 + .205 * (i / 3)), S * .165, S * .165);
                    dc.DrawRoundedRectangle(Ui.Brush(col[i]), null, r, 9, 9);
                }
            }
            return Ui.Bake(dv, S);
        }
        public static bool TrashFull()
        {
            SHQUERYRBINFO q = new SHQUERYRBINFO(); q.cb = Marshal.SizeOf(typeof(SHQUERYRBINFO));
            return N.SHQueryRecycleBin(null, ref q) == 0 && q.Items > 0;
        }
    }

    // ------------------------------------------------------------------ Janelas abertas
    public class WinInfo { public IntPtr H; public string Title, Aumid, ProcAumid, Exe; }

    public static class WinList
    {
        static readonly uint me = (uint)Process.GetCurrentProcess().Id;
        static readonly PKEY AppId = new PKEY("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5);

        public static bool IsOurs(IntPtr h) { uint p; N.GetWindowThreadProcessId(h, out p); return p == me; }

        public static List<WinInfo> All()
        {
            List<WinInfo> l = new List<WinInfo>();
            N.EnumWindows(delegate(IntPtr h, IntPtr x)
            {
                if (!N.IsWindowVisible(h)) return true;
                long ex = N.GetWindowLongPtr(h, -20).ToInt64(); bool app = (ex & 0x40000) != 0;
                if ((ex & 0x80) != 0 || (!app && (ex & 0x08000000) != 0)) return true;
                if (!app && N.GetWindow(h, 4) != IntPtr.Zero) return true;
                int cl; if (N.DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true;
                if (IsOurs(h) || N.IsDesktop(h)) return true;
                string t = N.TitleOf(h); if (t.Length == 0) return true;
                l.Add(Describe(h, t)); return true;
            }, IntPtr.Zero);
            return l;
        }
        public static WinInfo Describe(IntPtr h, string title)
        {
            WinInfo w = new WinInfo { H = h, Title = title, Aumid = "", ProcAumid = "", Exe = "" };
            IPropertyStore ps; Guid g = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
            if (N.SHGetPropertyStoreForWindow(h, ref g, out ps) == 0 && ps != null)
            {
                PKEY k = AppId; PROPVARIANT v;
                if (ps.GetValue(ref k, out v) == 0)
                {
                    if (v.vt == 31) w.Aumid = Marshal.PtrToStringUni(v.p) ?? "";
                    N.PropVariantClear(ref v);
                }
                Marshal.ReleaseComObject(ps);
            }
            uint pid; N.GetWindowThreadProcessId(h, out pid);
            IntPtr p = N.OpenProcess(0x1000, false, pid);
            if (p != IntPtr.Zero)
            {
                StringBuilder s = new StringBuilder(1024); int n = 1024;
                if (N.QueryFullProcessImageName(p, 0, s, ref n)) w.Exe = s.ToString();
                n = 512; s = new StringBuilder(512);
                if (N.GetApplicationUserModelId(p, ref n, s) == 0) w.ProcAumid = s.ToString();
                N.CloseHandle(p);
            }
            return w;
        }
        public static void Activate(IntPtr h)
        {
            if (N.IsIconic(h)) N.ShowWindowAsync(h, 9);
            N.SetForegroundWindow(h);
        }
    }

    // ------------------------------------------------------------------ Barra de tarefas do Windows
    public static class Taskbar
    {
        static bool hidden;
        static IEnumerable<IntPtr> Bars()
        {
            foreach (string c in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                IntPtr h = IntPtr.Zero;
                while ((h = N.FindWindowEx(IntPtr.Zero, h, c, null)) != IntPtr.Zero) yield return h;
            }
        }
        static APPBARDATA Data() { APPBARDATA d = new APPBARDATA(); d.cb = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = N.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null); return d; }
        public static void Hide()
        {
            if (!hidden)
            {
                APPBARDATA g = Data(); int st = N.SHAppBarMessage(4, ref g).ToInt32();
                // Guarda o estado original, sem sobrescrever se o programa caiu com a barra escondida.
                if (Cfg.Get("taskbarOriginal", "") == "") Cfg.Set("taskbarOriginal", st.ToString());
                APPBARDATA s = Data(); s.lParam = new IntPtr(st | 1); N.SHAppBarMessage(10, ref s);
                hidden = true;
            }
            foreach (IntPtr h in Bars()) if (N.IsWindowVisible(h)) N.ShowWindow(h, 0);
        }
        public static void Restore()
        {
            string o = Cfg.Get("taskbarOriginal", "");
            if (!hidden && o == "") return;
            foreach (IntPtr h in Bars()) N.ShowWindow(h, 8);
            int st; if (!int.TryParse(o, out st)) st = 2;
            APPBARDATA s = Data(); s.lParam = new IntPtr(st); N.SHAppBarMessage(10, ref s);
            hidden = false; Cfg.Set("taskbarOriginal", "");
        }
        // Ao desligar o PC no modo "no lugar da barra", ela fica em ocultar-automatico: assim nao aparece antes do MyDockGlass no proximo inicio.
        // Se o MyDockGlass nao abrir, basta encostar o mouse embaixo que ela aparece.
        public static void EndSession()
        {
            if (!Program.Replacing) { Restore(); return; }
            foreach (IntPtr h in Bars()) N.ShowWindow(h, 8);
        }
        public static void Apply() { if (Cfg.On("hidetaskbar", false)) Hide(); else Restore(); }
    }

    // ------------------------------------------------------------------ Visual
    public static class Ui
    {
        public static Brush Brush(string hex) { SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
        public static Brush Grad(string a, string b)
        {
            LinearGradientBrush g = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 90);
            g.Freeze(); return g;
        }
        public static BitmapSource Bake(Visual v, int s)
        {
            RenderTargetBitmap r = new RenderTargetBitmap(s, s, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
        // Superelipse: cantos com curva continua.
        public static Geometry Squircle(Rect r)
        {
            StreamGeometry g = new StreamGeometry(); double a = r.Width / 2, b = r.Height / 2, cx = r.X + a, cy = r.Y + b;
            using (StreamGeometryContext c = g.Open())
                for (int i = 0; i <= 160; i++)
                {
                    double t = i * Math.PI * 2 / 160, co = Math.Cos(t), si = Math.Sin(t);
                    Point p = new Point(cx + a * Math.Sign(co) * Math.Pow(Math.Abs(co), 2 / 5.0), cy + b * Math.Sign(si) * Math.Pow(Math.Abs(si), 2 / 5.0));
                    if (i == 0) c.BeginFigure(p, true, true); else c.LineTo(p, true, true);
                }
            g.Freeze(); return g;
        }
        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily Glyphs = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        public static TextBlock Text(string s, double size, bool bold)
        {
            return new TextBlock { Text = s, FontSize = size, FontFamily = Font, Foreground = Brushes.White, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
        }
        public static TextBlock Glyph(string s, double size)
        {
            return new TextBlock { Text = s, FontSize = size, FontFamily = Glyphs, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        }

        static ResourceDictionary res;
        static ResourceDictionary Res { get { return res ?? (res = (ResourceDictionary)XamlReader.Parse(Xaml)); } }
        public static ContextMenu Menu() { ContextMenu m = new ContextMenu { Style = (Style)Res["menu"] }; L.Tag(m); return m; }
        public static MenuItem Item(ItemsControl parent, string text, Action act) { return Item(parent, text, act, false); }
        public static MenuItem Item(ItemsControl parent, string text, Action act, bool check)
        {
            MenuItem m = new MenuItem { Style = (Style)Res["item"], Header = new TextBlock { Text = text, MaxWidth = 320, TextTrimming = TextTrimming.CharacterEllipsis }, IsChecked = check };
            System.Windows.Automation.AutomationProperties.SetName(m, text);
            if (act != null) m.Click += delegate(object s, RoutedEventArgs e)
            {
                e.Handled = true;
                // Espera o menu fechar antes de agir.
                m.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(delegate { try { act(); } catch (Exception ex) { Program.Log(ex); } }));
            };
            parent.Items.Add(m); return m;
        }
        public static void Icon(MenuItem m, string glyph) { TextBlock g = Glyph(glyph, 12); g.HorizontalAlignment = HorizontalAlignment.Center; m.Icon = g; }
        public static void Sep(ItemsControl parent) { parent.Items.Add(new Separator { Style = (Style)Res["sep"] }); }

        const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='menu' TargetType='ContextMenu'>
    <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/><Setter Property='FontSize' Value='13'/><Setter Property='Foreground' Value='#F2F2F4'/>
    <Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>
      <Border Background='#F5262629' BorderBrush='#3DFFFFFF' BorderThickness='1' CornerRadius='10' Padding='5' SnapsToDevicePixels='True'>
        <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></Border>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='sep' TargetType='Separator'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Rectangle Height='1' Fill='#26FFFFFF' Margin='10,5'/></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='item' TargetType='MenuItem'>
    <Setter Property='Foreground' Value='#F2F2F4'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>
      <Border x:Name='b' Background='Transparent' CornerRadius='6' MinWidth='180' Height='26'>
        <Grid><Grid.ColumnDefinitions><ColumnDefinition Width='24'/><ColumnDefinition/><ColumnDefinition Width='22'/></Grid.ColumnDefinitions>
          <TextBlock x:Name='c' Text='&#xE73E;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='11' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Hidden'/>
          <ContentPresenter ContentSource='Icon' HorizontalAlignment='Center' VerticalAlignment='Center'/><ContentPresenter Grid.Column='1' ContentSource='Header' VerticalAlignment='Center' Margin='3,0,0,0'/>
          <TextBlock x:Name='a' Grid.Column='2' Text='&#xE76C;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='9' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Hidden'/>
          <Popup x:Name='PART_Popup' AllowsTransparency='True' Placement='Right' HorizontalOffset='4' VerticalOffset='-6' Focusable='False'
                 IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}'>
            <Border Background='#F5262629' BorderBrush='#3DFFFFFF' BorderThickness='1' CornerRadius='10' Padding='5'><StackPanel IsItemsHost='True'/></Border>
          </Popup>
        </Grid></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#0A6CFF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='c' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='HasItems' Value='True'><Setter TargetName='a' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }

    // ------------------------------------------------------------------ Inicio
    public static class Program
    {
        public static DockWindow Dock; public static TopBar Bar; public static AppGrid Pad;

        public static void Log(Exception ex)
        {
            try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "erros.log"), DateTime.Now + "  " + ex + "\r\n"); } catch { }
        }

        // ---- inicio com o Windows
        // O programa se copia para uma pasta fixa do usuario, porque a pasta de onde foi aberto pode ser movida ou apagada.
        static readonly string TestRoot = Environment.GetEnvironmentVariable("MYDOCKGLASS_RAIZ"); // so para testes: nao mexe na inicializacao de verdade
        static string InstallDir { get { return TestRoot != null ? Path.Combine(TestRoot, "Programs", "MyDockGlass") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MyDockGlass"); } }
        static string StartupLink { get { return Path.Combine(TestRoot ?? Environment.GetFolderPath(Environment.SpecialFolder.Startup), "MyDockGlass.lnk"); } }
        static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
        static string InstalledExe { get { return Path.Combine(InstallDir, "MyDockGlass.exe"); } }
        static bool Installed { get { return string.Equals(Path.GetFullPath(Exe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase); } }
        const string Approved = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
        static bool ending;

        public static bool AutoStart
        {
            get
            {
                if (!File.Exists(StartupLink)) return false;
                byte[] b = TestRoot != null ? null : Microsoft.Win32.Registry.GetValue(Approved, "MyDockGlass.lnk", null) as byte[];
                return b == null || b.Length == 0 || (b[0] & 1) == 0; // impar = desativado no Gerenciador de Tarefas
            }
            set
            {
                if (!value) { File.Delete(StartupLink); return; }
                Install(true); if (!Installed) Relaunch();
            }
        }
        public static bool Replacing { get { return AutoStart && Cfg.On("hidetaskbar", false); } }
        public static void Replace(bool on)
        {
            Cfg.Set("hidetaskbar", on); Taskbar.Apply(); if (Dock != null) Dock.Reload(false);
            AutoStart = on;
        }
        static void Install(bool withConfig)
        {
            if (!Installed)
            {
                Directory.CreateDirectory(InstallDir); File.Copy(Exe, InstalledExe, true);
                string ini = Path.Combine(InstallDir, "mydockglass.ini"); if (File.Exists(Cfg.file) && (withConfig || !File.Exists(ini))) File.Copy(Cfg.file, ini, true);
            }
            dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic l = sh.CreateShortcut(StartupLink);
            l.TargetPath = InstalledExe; l.WorkingDirectory = InstallDir; l.Description = "MyDockGlass"; l.Save();
            if (TestRoot == null) using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Approved.Substring(18), true)) if (k != null) k.DeleteValue("MyDockGlass.lnk", false);
        }
        static void Start(string args) { Process.Start(new ProcessStartInfo(InstalledExe, args) { UseShellExecute = false, WorkingDirectory = InstallDir }); }
        static void Relaunch() { Start("--trocar " + Process.GetCurrentProcess().Id); Quit(); }
        // MyDockGlass.exe --instalar: instala ou atualiza, mantendo os ajustes que ja existem na pasta fixa.
        static int InstallNow()
        {
            EventWaitHandle q; if (EventWaitHandle.TryOpenExisting("MyDockGlass.Sair", out q)) q.Set();
            foreach (Process p in Process.GetProcessesByName("MyDockGlass")) if (p.Id != Process.GetCurrentProcess().Id && !p.WaitForExit(15000)) return 2;
            Cfg.Migrate(); Install(false); Cfg.file = Path.Combine(InstallDir, "mydockglass.ini"); Cfg.Load(); Cfg.Set("hidetaskbar", true); Start(""); return 0;
        }
        public static void ShowBar()
        {
            bool on = Cfg.On("topbar", true);
            if (on && Bar == null) { Bar = new TopBar(); Bar.Show(); }
            if (!on && Bar != null) { Bar.Close(); Bar = null; }
        }

        public static void Relabel() { L.Load(); if (Dock != null) Dock.Relabel(); if (Bar != null) Bar.Relabel(); if (Pad != null) Pad.Relabel(); if (Flyout.Current != null) Flyout.Current.Leave(null); }

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--instalar") { try { return InstallNow(); } catch (Exception ex) { Log(ex); return 1; } }
            bool swapped = args.Length > 1 && args[0] == "--trocar";
            if (swapped) try { Process.GetProcessById(int.Parse(args[1])).WaitForExit(15000); } catch (ArgumentException) { } // ja saiu
            Cfg.Load(); L.Load();
            Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            if (args.Length >= 2 && args[0] == "--render")
            {
                try { SelfTest.Run(args[1]); return 0; } catch (Exception ex) { Log(ex); return 1; }
            }
            Cfg.ReadOnly = args.Length >= 2 && args[0] == "--demo" && !(args.Length > 2 && args[2] == "inicio" && TestRoot != null);
            bool first; Mutex mx = new Mutex(true, "MyDockGlass.Instancia", out first);
            EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, "MyDockGlass.Sair"), show = new EventWaitHandle(false, EventResetMode.AutoReset, "MyDockGlass.Ajustes");
            bool wantQuit = args.Length > 0 && args[0] == "--sair";
            if (!first) { if (wantQuit) quit.Set(); else if (args.Length == 0) show.Set(); return 0; } // abrir de novo mostra os ajustes
            if (wantQuit) return 0;
            ThreadPool.RegisterWaitForSingleObject(quit, delegate { app.Dispatcher.BeginInvoke(new Action(Quit)); }, null, -1, false);
            ThreadPool.RegisterWaitForSingleObject(show, delegate { app.Dispatcher.BeginInvoke(new Action(delegate { SettingsWindow.Open(); })); }, null, -1, false);
            app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) { Log(e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log(e.ExceptionObject as Exception); Taskbar.Restore(); };
            app.Startup += delegate
            {
                Taskbar.Apply();
                Dock = new DockWindow(); Dock.Show();
                ShowBar();
                Pad = new AppGrid();
                if (args.Length >= 2 && args[0] == "--demo") { if (args.Length < 3) SelfTest.Demo(args[1]); else if (args[2] == "pastas") SelfTest.DemoFolders(args[1]); else if (args[2] == "paineis") SelfTest.DemoPanels(args[1]); else if (args[2] == "idiomas") SelfTest.DemoLangs(args[1]); else if (args[2] == "cliques") SelfTest.DemoClicks(args[1]); else if (args[2] == "inicio") SelfTest.DemoStart(); else SelfTest.DemoSettings(args[1]); }
                if (swapped) SettingsWindow.Open().Go(4);
            };
            app.SessionEnding += delegate { ending = true; Taskbar.EndSession(); };
            app.Run();
            if (Bar != null) Bar.Unregister();
            if (!ending) Taskbar.Restore();
            GC.KeepAlive(mx);
            return 0;
        }
        public static void Quit() { Application.Current.Shutdown(); }
    }
}
