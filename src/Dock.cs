using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MyDockGlass
{
    public enum Kind { App, Pad, Trash, Sep }

    public class DockItem
    {
        public Kind Kind; public string Id = "", Name = "", Exe = "", ExeDir = "";
        public bool Pinned, Leaving;
        public List<WinInfo> Windows = new List<WinInfo>();
        public Border Host; public Image Img; public FrameworkElement Mark;
        public double Appear, X, Size, BounceT = -1;
    }

    public class DockWindow : Window
    {
        public readonly Canvas Root = new Canvas();
        readonly Border bar = new Border(), tip = new Border();
        readonly TextBlock tipText = Ui.Text("", 13, false);
        readonly List<DockItem> items = new List<DockItem>();
        readonly Glass glass = new Glass();
        readonly Preview preview = new Preview();
        readonly DispatcherTimer poll = new DispatcherTimer(DispatcherPriority.Input), refresh = new DispatcherTimer();
        readonly Stopwatch clock = Stopwatch.StartNew();

        IntPtr hwnd; MONITORINFO mon; double dpi = 1.25, W = 1536, H = 260, winTop;
        double S, Mag, amt, slide, mx, left, width, last; const double Gap = 5, PadX = 9, PadT = 7, PadB = 11, Gutter = 6;
        double BarH { get { return PadT + S + PadB; } }
        bool inside, running, wantHide, fullscreen, gone, menuOpen, trashFull; int tick; double leftAt, calmAt;
        DockItem hover, pressed; Point pressAt; bool dragging; double hoverAt, previewOffAt; bool previewBlocked;

        public DockWindow()
        {
            Title = "MyDockGlass"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = null;
            ShowInTaskbar = false; ShowActivated = false; Topmost = true; Content = Root; AllowDrop = true; UseLayoutRounding = false;
            bar.BorderThickness = new Thickness(1); bar.BorderBrush = Ui.Brush("#42FFFFFF");
            tip.Background = Ui.Brush("#EB2A2A2E"); tip.BorderBrush = Ui.Brush("#3DFFFFFF"); tip.BorderThickness = new Thickness(1);
            tip.CornerRadius = new CornerRadius(7); tip.Padding = new Thickness(11, 4, 11, 5); tip.Child = tipText; tip.IsHitTestVisible = false; tip.Visibility = Visibility.Hidden;
            Root.Children.Add(bar); Root.Children.Add(tip); Panel.SetZIndex(tip, 50);
            L.Tag(this); LoadPins(); Metrics(); Arrange();

            SourceInitialized += OnReady;
            Closed += delegate { Program.Quit(); poll.Stop(); refresh.Stop(); CompositionTarget.Rendering -= OnRender; };
            Root.MouseLeftButtonDown += OnDown; Root.MouseMove += OnMove; Root.MouseLeftButtonUp += OnUp; Root.MouseRightButtonUp += OnRight;
            Root.MouseDown += delegate(object s, MouseButtonEventArgs e)
            {
                DockItem it = At(Cursor2().X);
                if (e.ChangedButton == MouseButton.Middle && it != null && it.Kind == Kind.App) Open(it);
            };
            Drop += OnDrop;
            DragOver += delegate(object s, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; };
        }

        // ---------------------------------------------------------------- itens
        static readonly string[] Defaults = {
            "Microsoft.Windows.Explorer", "Chrome", "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App", "com.squirrel.Discord.Discord",
            "Claude_pzs8sxrjxfjjc!Claude", @"{6D809377-6AF0-444B-8957-A3773F02200E}\Android\Android Studio\bin\studio64.exe", "Google.AntigravityIDE",
            "Microsoft.WindowsTerminal_8wekyb3d8bbwe!App", @"{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}\Steam\Steam.exe",
            "Microsoft.WindowsStore_8wekyb3d8bbwe!App", "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel" };

        void LoadPins()
        {
            if (Cfg.Fresh) { Cfg.Pins.AddRange(Defaults.Where(i => Shell.InAppsFolder(i) && !Shell.Dead(i))); Cfg.Set("iniciado", true); }
            items.Add(Make(Kind.Pad, "@pad", L.T("Grade de apps")));
            foreach (string id in Cfg.Pins) if (Shell.Exists(id) && !Shell.Dead(id)) { DockItem d = Make(Kind.App, id, null); d.Pinned = true; items.Add(d); }
            items.Add(Make(Kind.Sep, "@sep1", "")); items.Add(Make(Kind.Sep, "@sep2", ""));
            items.Add(Make(Kind.Trash, "shell:RecycleBinFolder", L.T("Lixeira")));
            foreach (DockItem d in items) d.Appear = 1;
            items.First(i => i.Id == "@sep1").Appear = 0;
        }

        DockItem Make(Kind k, string id, string name)
        {
            DockItem d = new DockItem { Kind = k, Id = id, Name = name ?? Shell.NameOf(id) };
            if (k == Kind.App)
            {
                d.Exe = Shell.TargetOf(id);
                if (d.Exe.Length > 0) d.ExeDir = GroupDir(d.Exe);
            }
            if (k == Kind.Sep) { d.Mark = new Rectangle { Width = 1, Fill = Ui.Brush("#4DFFFFFF"), IsHitTestVisible = false }; }
            else
            {
                d.Img = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false };
                RenderOptions.SetBitmapScalingMode(d.Img, BitmapScalingMode.HighQuality);
                d.Host = new Border { Background = Ui.Brush("#01000000"), Child = d.Img };
                System.Windows.Automation.AutomationProperties.SetName(d.Host, d.Name);
                d.Mark = new Ellipse { Width = 4, Height = 4, Fill = Ui.Brush("#E6FFFFFF"), IsHitTestVisible = false, Opacity = 0 };
                SetIcon(d); Root.Children.Add(d.Host);
            }
            Root.Children.Add(d.Mark);
            return d;
        }
        public void Relabel()
        {
            L.Tag(this);
            foreach (DockItem d in items.Where(i => i.Kind == Kind.Pad || i.Kind == Kind.Trash)) { d.Name = d.Kind == Kind.Pad ? L.T("Grade de apps") : L.T("Lixeira"); System.Windows.Automation.AutomationProperties.SetName(d.Host, d.Name); }
        }
        void SetIcon(DockItem d)
        {
            if (d.Kind == Kind.Pad) d.Img.Source = Shell.AppGridIcon();
            else if (d.Kind == Kind.Trash) d.Img.Source = Shell.Icon(d.Id, false);
            else if (d.Kind == Kind.App) d.Img.Source = Shell.Icon(d.Id, Cfg.On("tiles", true));
        }
        // Pasta usada para reconhecer programas que abrem por um iniciador (Discord, Steam...).
        static string GroupDir(string exe)
        {
            string dir = System.IO.Path.GetDirectoryName(exe) ?? "", win = Environment.GetEnvironmentVariable("WINDIR") ?? "";
            if (dir.Split('\\').Length < 3 || dir.StartsWith(win, StringComparison.OrdinalIgnoreCase)) return "";
            return dir + "\\";
        }

        static bool Eq(string a, string b) { return a.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        DockItem Match(WinInfo w, IEnumerable<DockItem> set)
        {
            DockItem r = set.FirstOrDefault(i => Eq(w.Aumid, i.Id)) ?? set.FirstOrDefault(i => Eq(w.Exe, i.Exe) || Eq(w.Exe, i.Id));
            if (r == null && w.Exe.IndexOf("\\steamapps\\", StringComparison.OrdinalIgnoreCase) < 0)
                r = set.FirstOrDefault(i => i.ExeDir.Length > 0 && w.Exe.StartsWith(i.ExeDir, StringComparison.OrdinalIgnoreCase));
            return r ?? set.FirstOrDefault(i => Eq(w.ProcAumid, i.Id));
        }

        void Sync()
        {
            Dictionary<DockItem, List<WinInfo>> map = new Dictionary<DockItem, List<WinInfo>>(); bool changed = false;
            foreach (WinInfo w in WinList.All())
            {
                DockItem it = Match(w, items.Where(i => i.Kind == Kind.App && !i.Leaving).ToList());
                if (it == null)
                {
                    string id = w.Aumid.Length > 0 && Shell.InAppsFolder(w.Aumid) ? w.Aumid : w.ProcAumid.Length > 0 && Shell.InAppsFolder(w.ProcAumid) ? w.ProcAumid : w.Exe;
                    if (id.Length == 0) continue;
                    it = Make(Kind.App, id, null); items.Add(it); changed = true;
                }
                if (!map.ContainsKey(it)) map[it] = new List<WinInfo>();
                map[it].Add(w);
            }
            foreach (DockItem i in items.Where(x => x.Kind == Kind.App))
            {
                List<WinInfo> l; i.Windows = map.TryGetValue(i, out l) ? l : new List<WinInfo>();
                double op = i.Windows.Count > 0 ? 1 : 0; if (i.Mark.Opacity != op) i.Mark.Opacity = op;
                if (!i.Pinned && i.Windows.Count == 0 && !i.Leaving) { i.Leaving = true; changed = true; }
            }
            bool full = Shell.TrashFull();
            if (full != trashFull) { trashFull = full; SetIcon(items.First(i => i.Kind == Kind.Trash)); }
            if (changed) { Arrange(); Wake(); }
        }

        void Arrange()
        {
            List<DockItem> o = new List<DockItem>();
            o.AddRange(items.Where(i => i.Kind == Kind.Pad));
            o.AddRange(items.Where(i => i.Kind == Kind.App && i.Pinned));
            o.Add(items.First(i => i.Id == "@sep1"));
            o.AddRange(items.Where(i => i.Kind == Kind.App && !i.Pinned));
            o.Add(items.First(i => i.Id == "@sep2")); o.Add(items.First(i => i.Kind == Kind.Trash));
            items.Clear(); items.AddRange(o);
        }
        public void Pin(string id)
        {
            DockItem d = items.FirstOrDefault(i => i.Id == id);
            if (d == null) { d = Make(Kind.App, id, null); items.Add(d); }
            d.Pinned = true; d.Leaving = false; Arrange(); SavePins(); Wake();
        }
        public void Raise() { N.SetWindowPos(hwnd, N.TOPMOST, 0, 0, 0, 0, 0x13); Wake(); }
        void SavePins() { Cfg.Pins = items.Where(i => i.Kind == Kind.App && i.Pinned).Select(i => i.Id).ToList(); Cfg.Save(); Cfg.Notify(); }
        public IEnumerable<DockItem> Pins { get { return items.Where(i => i.Kind == Kind.App && i.Pinned); } }
        public void MovePin(DockItem it, int by)
        {
            List<DockItem> p = Pins.ToList(); int a = p.IndexOf(it), b = a + by; if (a < 0 || b < 0 || b >= p.Count) return;
            int ia = items.IndexOf(it), ib = items.IndexOf(p[b]); items[ia] = p[b]; items[ib] = it; SavePins(); Wake();
        }
        public void Unpin(DockItem it) { it.Pinned = false; Arrange(); SavePins(); Sync(); Wake(); }

        // ---------------------------------------------------------------- janela e posicao
        void Metrics()
        {
            S = Cfg.Num("size", 50); Mag = Cfg.On("magnify", true) ? Cfg.Num("mag", 1.75) : 1;
            H = Math.Ceiling(S * Math.Max(Mag, 1.4) + 110);
            bar.CornerRadius = new CornerRadius(BarH * .33);
            glass.Refresh(mon.Mon.H > 0 ? (double)mon.Mon.W / mon.Mon.H : 16 / 9.0);
            bar.Background = Cfg.On("blur", true) && glass.Brush != null ? (Brush)glass.Brush : Ui.Brush("#D92C2C31");
        }
        void OnReady(object s, EventArgs e)
        {
            hwnd = new WindowInteropHelper(this).Handle; N.MakeOverlay(this, true);
            dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
            preview.Dpi = dpi; new WindowInteropHelper(preview).EnsureHandle();
            Metrics(); Position(true); trashFull = Shell.TrashFull();
            Sync(); foreach (DockItem d in items) if (d.Kind != Kind.Sep) d.Appear = 1;
            slide = H; Wake();
            poll.Interval = TimeSpan.FromMilliseconds(30); poll.Tick += OnPoll; poll.Start();
            refresh.Interval = TimeSpan.FromMilliseconds(700); refresh.Tick += delegate { try { OnRefresh(); } catch (Exception ex) { Program.Log(ex); } }; refresh.Start();
        }
        void Position(bool force)
        {
            MONITORINFO m = N.Primary();
            if (!force && m.Work.B == mon.Work.B && m.Mon.W == mon.Mon.W && m.Mon.H == mon.Mon.H) return;
            mon = m; W = m.Mon.W / dpi; winTop = m.Work.B / dpi - H;
            Left = m.Mon.L / dpi; Top = winTop; Width = W; Height = H; Wake();
        }
        void OnRefresh()
        {
            if (Cfg.On("hidetaskbar", false)) Taskbar.Hide();
            Position(false); if (!dragging) Sync();
            if (glass.Refresh((double)mon.Mon.W / mon.Mon.H)) { Metrics(); Wake(); }
            foreach (DockItem i in items) if (i.BounceT >= 0 && i.Windows.Count > 0 && i.BounceT > .5) i.BounceT = -i.BounceT - 1; // termina no proximo toque
        }
        public void Reload(bool icons)
        {
            Metrics(); if (icons) foreach (DockItem d in items) if (d.Kind == Kind.App) SetIcon(d);
            Position(true); Wake();
        }

        // ---------------------------------------------------------------- animacao
        void Wake() { if (running || hwnd == IntPtr.Zero) return; running = true; last = clock.Elapsed.TotalSeconds; calmAt = last; CompositionTarget.Rendering += OnRender; }

        void OnPoll(object s, EventArgs e)
        {
            POINT p; N.GetCursorPos(out p); double now = clock.Elapsed.TotalSeconds;
            if (tick++ % 5 == 0) { wantHide = Overlapped(); bool fs = N.IsFullscreen(N.GetForegroundWindow()); if (fs != fullscreen) { fullscreen = fs; Wake(); } }
            double x = (p.X - mon.Mon.L) / dpi, y = p.Y / dpi - winTop, top = H - Gutter - BarH + slide;
            bool was = inside, inX = x >= left && x <= left + width;
            double reach = amt > .3 ? S * (Mag - 1) : 0;
            inside = !fullscreen && inX && y >= top - reach && y <= H && slide < H * .5;
            // Encostar o mouse na borda de baixo chama o Dock; passar pela barra do Windows nao o esconde.
            bool edge = !fullscreen && inX && (p.Y >= mon.Mon.B - 2 || (slide < H * .5 && y >= top - reach && p.Y <= mon.Mon.B));
            if (edge || inside || menuOpen || preview.IsOpen || dragging) leftAt = now;
            if (inside != was) Wake();
            bool hide = Hide(now); if (hide != (slide > .5) || inside) Wake();
            HoverPreview(p, now);
        }
        bool Hide(double now)
        {
            if (fullscreen) return true;
            if (SettingsWindow.Focused) return false; // deixa ver as mudancas enquanto ajusta
            if (now - leftAt < .35) return false;
            string m = Cfg.Get("hide", "smart");
            return m == "always" || (m == "smart" && wantHide);
        }
        bool Overlapped()
        {
            IntPtr f = N.GetForegroundWindow();
            if (N.IsDesktop(f) || WinList.IsOurs(f) || N.IsIconic(f) || !N.IsWindowVisible(f)) return false;
            string c = N.ClassOf(f); if (c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow") return false;
            RECT r; N.GetWindowRect(f, out r);
            double t = mon.Work.B - (Gutter + BarH) * dpi;
            return r.B > t + 6 && r.T < mon.Work.B && r.R > left * dpi + mon.Mon.L && r.L < (left + width) * dpi + mon.Mon.L;
        }
        static double Ease(double v, double to, double dt, double speed) { double r = to + (v - to) * Math.Exp(-dt * speed); return Math.Abs(r - to) < .002 ? to : r; }

        void OnRender(object s, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(.05, now - last); if (dt <= 0) return; last = now;
            POINT p; N.GetCursorPos(out p); double x = (p.X - mon.Mon.L) / dpi;
            bool hide = Hide(now), busy = inside || dragging;
            double a0 = amt, s0 = slide;
            amt = Ease(amt, (inside || dragging) && !menuOpen ? 1 : 0, dt, 15);
            mx = a0 < .05 ? x : Ease(mx, x, dt, 45);
            slide = Ease(slide, hide ? BarH + Gutter + 6 : 0, dt, 13); if (Math.Abs(slide - (hide ? BarH + Gutter + 6 : 0)) < .4) slide = hide ? BarH + Gutter + 6 : 0;
            bool any = items.Any(i => i.Kind == Kind.App && !i.Pinned && !i.Leaving);
            foreach (DockItem i in items.ToList())
            {
                double to = i.Leaving || (i.Id == "@sep1" && !any) ? 0 : 1;
                if (i.Appear != to) { i.Appear = Ease(i.Appear, to, dt, 12); busy = true; }
                if (i.Leaving && i.Appear <= .01) { Root.Children.Remove(i.Host); Root.Children.Remove(i.Mark); items.Remove(i); if (hover == i) hover = null; continue; }
                if (i.BounceT >= 0) { i.BounceT += dt; if (i.BounceT > 6 * Period) i.BounceT = -1; busy = true; }
                else if (i.BounceT < -1)
                {
                    double t = -i.BounceT - 1; int n = (int)(t / Period); t += dt; i.BounceT = (int)(t / Period) > n ? -1 : -t - 1; busy = true;
                }
            }
            Place();
            if (fullscreen && slide > 0 && slide == s0 && !gone) { gone = true; N.ShowWindow(hwnd, 0); }
            else if (!fullscreen && gone) { gone = false; N.ShowWindow(hwnd, 4); N.SetWindowPos(hwnd, N.TOPMOST, 0, 0, 0, 0, 0x13); }
            if (busy || amt != a0 || slide != s0) calmAt = now;
            if (now - calmAt > .25) { running = false; CompositionTarget.Rendering -= OnRender; }
        }
        const double Period = .62;

        double Rest(DockItem i) { return (i.Kind == Kind.Sep ? 13 : S + Gap) * i.Appear; }

        // Calcula o zoom: cada icone cresce conforme a distancia ate o cursor, mantendo fixo o ponto sob ele.
        public void Place()
        {
            double total = items.Sum(i => Rest(i)), start = (W - total) / 2, m = Math.Max(start, Math.Min(start + total, mx));
            double range = (S + Gap) * 2.9, acc = 0, grown = 0, anchor = 0; bool found = false;
            foreach (DockItem i in items)
            {
                double r = Rest(i), d = Math.Abs(m - (start + acc + r / 2));
                double f = d < range ? Math.Pow(Math.Cos(Math.PI * d / (2 * range)), 2) : 0;
                double cell = i.Kind == Kind.Sep ? r : (S * (1 + (Mag - 1) * amt * f) + Gap) * i.Appear;
                if (!found && m <= start + acc + r + 1e-6) { anchor = grown + (r > 0 ? (m - start - acc) / r : 0) * cell; found = true; }
                i.X = grown; i.Size = cell; acc += r; grown += cell;
            }
            if (!found) anchor = grown;
            double x0 = m - anchor, top = H - Gutter - BarH + slide; left = x0 - PadX; width = grown + 2 * PadX;
            Canvas.SetLeft(bar, left); Canvas.SetTop(bar, top); bar.Width = width; bar.Height = BarH;

            foreach (DockItem i in items)
            {
                i.X += x0;
                if (i.Kind == Kind.Sep)
                {
                    i.Mark.Height = S * .8; Canvas.SetLeft(i.Mark, i.X + i.Size / 2); Canvas.SetTop(i.Mark, top + PadT + S * .1); i.Mark.Opacity = i.Appear; continue;
                }
                double sz = Math.Max(0, i.Size - Gap * i.Appear), t = Math.Abs(i.BounceT) - (i.BounceT < -1 ? 1 : 0);
                double hop = i.BounceT == -1 ? 0 : Math.Abs(Math.Sin(Math.PI * t / Period)) * S * .5;
                double y = top + PadT + S - sz - hop;
                i.Host.Width = i.Host.Height = sz; i.Host.Opacity = i == pressed && !dragging ? .65 : Math.Min(1, i.Appear * 1.2);
                Canvas.SetLeft(i.Host, i.X + Gap * i.Appear / 2); Canvas.SetTop(i.Host, y);
                Canvas.SetLeft(i.Mark, i.X + i.Size / 2 - 2); Canvas.SetTop(i.Mark, top + PadT + S + 3.5);
            }

            DockItem h = inside && !menuOpen && !dragging ? At(mx) : null;
            if (h != hover) { hover = h; hoverAt = clock.Elapsed.TotalSeconds; previewBlocked = false; }
            if (h != null && h.Kind != Kind.Sep && amt > .2 && !preview.IsOpen)
            {
                if (tipText.Text != h.Name) tipText.Text = h.Name;
                tip.Visibility = Visibility.Visible; tip.Opacity = amt; tip.Measure(new Size(400, 100));
                double hop = top + PadT + S - (h.Size - Gap);
                Canvas.SetLeft(tip, h.X + h.Size / 2 - tip.DesiredSize.Width / 2); Canvas.SetTop(tip, hop - 38);
            }
            else tip.Visibility = Visibility.Hidden;

            if (glass.Brush != null)
            {
                double sh = mon.Mon.H > 0 ? mon.Mon.H / dpi : 864;
                glass.Brush.Viewbox = new Rect(left / W, Math.Min((winTop + top) / sh, 1 - BarH / sh), width / W, BarH / sh);
            }
        }
        public void Pose(double fraction, bool withBounce)
        {
            W = 1536; amt = 1; slide = 0; Place(); mx = left + width * fraction; inside = true; if (withBounce) items[2].BounceT = Period / 2; Place(); Place();
        }

        // ---------------------------------------------------------------- previas
        void HoverPreview(POINT p, double now)
        {
            if (!Cfg.On("previews", true)) { if (preview.IsOpen) preview.Close2(); return; }
            bool can = inside && !menuOpen && !dragging && pressed == null && !previewBlocked && hover != null && hover.Kind == Kind.App && hover.Windows.Count > 0;
            if (can)
            {
                previewOffAt = now;
                if (now - hoverAt > (preview.IsOpen ? .08 : .45) && preview.For != hover)
                {
                    double top = winTop + H - Gutter - BarH + PadT - S * (Mag - 1) - 10;
                    preview.Open(hover, (hover.X + hover.Size / 2) * dpi + mon.Mon.L, top * dpi, mon); tip.Visibility = Visibility.Hidden;
                }
            }
            else if (preview.IsOpen)
            {
                if (preview.Contains(p, (int)(S * dpi)) && !menuOpen) previewOffAt = now;
                if (now - previewOffAt > .25 || menuOpen) { preview.Close2(); Wake(); }
            }
        }

        // ---------------------------------------------------------------- mouse
        DockItem At(double x) { return items.FirstOrDefault(i => x >= i.X && x < i.X + i.Size && i.Kind != Kind.Sep && !i.Leaving); }

        Point Cursor2() { POINT p; N.GetCursorPos(out p); return new Point((p.X - mon.Mon.L) / dpi, p.Y / dpi - winTop); }

        void OnDown(object s, MouseButtonEventArgs e) { pressAt = Cursor2(); pressed = At(pressAt.X); if (pressed != null) Root.CaptureMouse(); else Program.Pad.Dismiss(); Wake(); }
        void OnMove(object s, MouseEventArgs e)
        {
            if (pressed == null || !Root.IsMouseCaptured) return;
            Point p = Cursor2();
            if (!dragging && Math.Abs(p.X - pressAt.X) > 9 && pressed.Kind == Kind.App && pressed.Pinned) { dragging = true; preview.Close2(); Wake(); }
            if (!dragging) return;
            DockItem o = At(p.X);
            if (o == null || o == pressed || !o.Pinned) return;
            int a = items.IndexOf(pressed), b = items.IndexOf(o); double mid = o.X + o.Size / 2;
            if ((a < b && p.X > mid) || (a > b && p.X < mid)) { items.RemoveAt(a); items.Insert(b, pressed); }
        }
        void OnUp(object s, MouseButtonEventArgs e)
        {
            DockItem it = pressed; bool d = dragging; pressed = null; dragging = false; Root.ReleaseMouseCapture(); Wake();
            if (d) { SavePins(); return; }
            if (it == null || At(Cursor2().X) != it) return;
            preview.Close2(); previewBlocked = true; Click(it);
        }
        void Open(DockItem it) { it.BounceT = 0; Shell.Launch(it.Id); Wake(); }
        public DockItem Find(string id) { return items.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase)); }
        public POINT CenterOf(DockItem i) { POINT p = new POINT(); p.X = (int)((i.X + i.Size / 2) * dpi) + mon.Mon.L; p.Y = (int)((winTop + H - Gutter - BarH + slide + PadT + S / 2) * dpi); return p; }
        public void DemoClick(DockItem i)
        {
            foreach (RoutedEvent ev in new[] { UIElement.MouseLeftButtonDownEvent, UIElement.MouseLeftButtonUpEvent })
                Root.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = ev });
        }
        public bool Receives(POINT p) { return N.WindowFromPoint(p) == hwnd; }
        public void DemoMenu() { ContextMenu m = Ui.Menu(); Settings(m); ShowMenu(m, Root, W / 2, H - Gutter - BarH - 6, PlacementMode.Top); Demo = m; }
        public ContextMenu Demo;
        void Click(DockItem it)
        {
            if (it.Kind == Kind.Pad) { Program.Pad.Toggle(); return; }
            Program.Pad.Dismiss();
            if (it.Kind == Kind.Trash) { Shell.Launch(it.Id); return; }
            it.Windows = it.Windows.Where(w => N.IsWindow(w.H)).ToList();
            if (it.Windows.Count == 0) { Open(it); return; }
            IntPtr f = N.GetForegroundWindow();
            if (!it.Windows.Any(w => w.H == f)) WinList.Activate(it.Windows[0].H);
            else if (it.Windows.Count > 1) WinList.Activate(it.Windows[it.Windows.Count - 1].H);
            else N.ShowWindowAsync(f, 6);
        }
        void OnDrop(object s, DragEventArgs e)
        {
            string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null) return;
            foreach (string path in f)
            {
                if (items.Any(i => i.Id == path)) continue;
                DockItem d = Make(Kind.App, path, System.IO.Path.GetFileNameWithoutExtension(path)); d.Pinned = true;
                items.Insert(items.FindIndex(i => i.Id == "@sep1"), d);
            }
            SavePins(); Arrange(); Wake();
        }

        // ---------------------------------------------------------------- menus
        void OnRight(object s, MouseButtonEventArgs e)
        {
            Point p = Cursor2(); DockItem it = At(p.X); ContextMenu m = Ui.Menu(); preview.Close2();
            if (it == null || it.Kind == Kind.Pad) Settings(m);
            else if (it.Kind == Kind.Trash)
            {
                Ui.Item(m, L.T("Abrir"), delegate { Shell.Launch(it.Id); });
                Ui.Item(m, L.T("Esvaziar Lixeira…"), delegate { N.SHEmptyRecycleBin(IntPtr.Zero, null, 0); }).IsEnabled = trashFull; // o Windows pede confirmacao
            }
            else
            {
                foreach (WinInfo w in it.Windows.Take(12)) { IntPtr h = w.H; Ui.Item(m, w.Title, delegate { WinList.Activate(h); }); }
                if (it.Windows.Count > 0) Ui.Sep(m);
                Ui.Item(m, it.Windows.Count > 0 ? L.T("Nova janela") : L.T("Abrir"), delegate { Open(it); });
                Ui.Item(m, L.T("Manter no Dock"), delegate { it.Pinned = !it.Pinned; Arrange(); SavePins(); Sync(); Wake(); }, it.Pinned);
                if (it.Windows.Count > 0)
                {
                    Ui.Sep(m);
                    Ui.Item(m, it.Windows.Count > 1 ? L.T("Fechar todas as janelas") : L.T("Fechar"), delegate { foreach (WinInfo w in it.Windows) N.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); });
                }
            }
            ShowMenu(m, Root, it != null ? it.X : p.X, H - Gutter - BarH + PadT - (it != null ? it.Size - Gap - S : 0) - 6, PlacementMode.Top);
        }
        public void ShowMenu(ContextMenu m, UIElement target, double x, double y, PlacementMode mode)
        {
            IntPtr prev = N.GetForegroundWindow(), own = ((HwndSource)PresentationSource.FromVisual(target)).Handle;
            m.PlacementTarget = target; m.Placement = mode; m.PlacementRectangle = new Rect(x, y, 1, 1);
            menuOpen = true; Wake();
            m.Closed += delegate { menuOpen = false; leftAt = clock.Elapsed.TotalSeconds; if (N.GetForegroundWindow() == own) N.SetForegroundWindow(prev); Wake(); };
            N.SetForegroundWindow(own); // sem isso o menu nao fecha ao clicar fora
            m.IsOpen = true;
        }

        public void Settings(ItemsControl m)
        {
            Ui.Item(m, L.T("Todos os ajustes…"), delegate { SettingsWindow.Open(); }); Ui.Sep(m);
            MenuItem size = Ui.Item(m, L.T("Tamanho"), null);
            foreach (var o in new[] { new { t = L.T("Pequeno"), v = "40" }, new { t = L.T("Médio"), v = "50" }, new { t = L.T("Grande"), v = "62" } })
            { string v = o.v; Ui.Item(size, o.t, delegate { Cfg.Set("size", v); Reload(false); }, Cfg.Get("size", "50") == v); }
            MenuItem zoom = Ui.Item(m, L.T("Zoom ao passar o mouse"), null);
            foreach (var o in new[] { new { t = L.T("Desligado"), v = "1" }, new { t = L.T("Suave"), v = "1.4" }, new { t = L.T("Normal"), v = "1.75" }, new { t = L.T("Forte"), v = "2.2" } })
            { string v = o.v; Ui.Item(zoom, o.t, delegate { Cfg.Set("mag", v); Reload(false); }, Cfg.Get("mag", "1.75") == v); }
            MenuItem hide = Ui.Item(m, L.T("Ocultar o Dock"), null);
            foreach (var o in new[] { new { t = L.T("Quando uma janela encostar"), v = "smart" }, new { t = L.T("Sempre"), v = "always" }, new { t = L.T("Nunca"), v = "never" } })
            { string v = o.v; Ui.Item(hide, o.t, delegate { Cfg.Set("hide", v); Wake(); }, Cfg.Get("hide", "smart") == v); }
            Ui.Sep(m);
            Toggle(m, L.T("Ícones em blocos arredondados"), "tiles", true, delegate { Reload(true); Program.Pad.Reset(); });
            Toggle(m, L.T("Fundo de vidro desfocado"), "blur", true, delegate { Reload(false); });
            Toggle(m, L.T("Prévias das janelas"), "previews", true, null);
            Toggle(m, L.T("Barra superior"), "topbar", true, Program.ShowBar);
            Toggle(m, L.T("CPU e memória na barra superior"), "stats", true, null);
            Ui.Sep(m);
            Toggle(m, L.T("Esconder a barra do Windows"), "hidetaskbar", false, delegate { Taskbar.Apply(); Position(false); });
            Ui.Item(m, L.T("Iniciar com o Windows"), delegate { Program.AutoStart = !Program.AutoStart; }, Program.AutoStart);
            Ui.Sep(m);
            Ui.Item(m, L.T("Encerrar o MyDockGlass"), Program.Quit);
        }
        static void Toggle(ItemsControl m, string text, string key, bool def, Action after)
        {
            bool on = Cfg.On(key, def); Ui.Item(m, text, delegate { Cfg.Set(key, !on); if (after != null) after(); }, on);
        }
    }
}
