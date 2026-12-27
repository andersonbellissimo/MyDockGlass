using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MyDockGlass
{
    // ================================================================== Previas ao vivo das janelas
    public class Preview : Window
    {
        public double Dpi = 1.25; public DockItem For; public bool IsOpen { get { return For != null; } }
        readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5) };
        readonly List<IntPtr> thumbs = new List<IntPtr>(); IntPtr hwnd;

        public Preview()
        {
            Title = "MyDockGlass previas"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
            Background = Ui.Brush("#242428"); Content = row; Left = Top = -4000; Width = Height = 100;
            SourceInitialized += delegate
            {
                hwnd = new WindowInteropHelper(this).Handle; N.MakeOverlay(this, true);
                int round = 2; N.DwmSetWindowAttribute(hwnd, 33, ref round, 4);
                int border = 0x00504A4A; N.DwmSetWindowAttribute(hwnd, 34, ref border, 4);
            };
        }
        void Drop2() { foreach (IntPtr t in thumbs) N.DwmUnregisterThumbnail(t); thumbs.Clear(); }

        public void Open(DockItem it, double centerPx, double bottomPx, MONITORINFO mon)
        {
            Drop2(); row.Children.Clear(); For = it;
            List<WinInfo> ws = it.Windows.Where(w => N.IsWindow(w.H)).Take(6).ToList();
            if (ws.Count == 0) { Close2(); return; }
            double cw = Math.Min(230, (mon.Mon.W / Dpi - 40) / ws.Count - 10), th = cw * .6, w0 = ws.Count * (cw + 10) + 10, h0 = th + 48;
            foreach (WinInfo w in ws) row.Children.Add(Card(it, w, cw, th));
            Width = w0; Height = h0;
            double x = Math.Max(mon.Mon.L + 8, Math.Min(mon.Mon.R - w0 * Dpi - 8, centerPx - w0 * Dpi / 2)), y = bottomPx - h0 * Dpi;
            Left = x / Dpi; Top = y / Dpi;
            if (!IsVisible) Show();
            N.SetWindowPos(hwnd, N.TOPMOST, (int)x, (int)y, (int)(w0 * Dpi), (int)(h0 * Dpi), 0x10);
            for (int i = 0; i < ws.Count; i++)
            {
                if (N.IsIconic(ws[i].H)) continue; // minimizada: fica o icone do app
                IntPtr t; if (N.DwmRegisterThumbnail(hwnd, ws[i].H, out t) != 0) continue;
                thumbs.Add(t); SIZE sz; N.DwmQueryThumbnailSourceSize(t, out sz); if (sz.W < 1 || sz.H < 1) continue;
                double bw = cw - 12, bh = th - 4, k = Math.Min(bw / sz.W, bh / sz.H), tw = sz.W * k, tth = sz.H * k;
                double tx = 5 + i * (cw + 10) + 5 + (cw - tw) / 2, ty = 5 + 32 + (bh - tth) / 2;
                THUMBPROPS p = new THUMBPROPS(); p.Flags = 1 | 4 | 8; p.Opacity = 255; p.Visible = true;
                p.Dest.L = (int)(tx * Dpi); p.Dest.T = (int)(ty * Dpi); p.Dest.R = (int)((tx + tw) * Dpi); p.Dest.B = (int)((ty + tth) * Dpi);
                N.DwmUpdateThumbnailProperties(t, ref p);
            }
        }
        FrameworkElement Card(DockItem it, WinInfo w, double cw, double th)
        {
            Border b = new Border { Width = cw, Height = th + 38, Margin = new Thickness(5, 0, 5, 0), CornerRadius = new CornerRadius(7), Background = Brushes.Transparent };
            DockPanel d = new DockPanel(); b.Child = d;
            DockPanel head = new DockPanel { Height = 30, Margin = new Thickness(8, 0, 4, 0) }; DockPanel.SetDock(head, System.Windows.Controls.Dock.Top); d.Children.Add(head);
            Border x = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Brushes.Transparent, Child = new TextBlock { Text = "\uE711", FontFamily = Ui.Glyphs, FontSize = 9, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            System.Windows.Automation.AutomationProperties.SetName(x, L.T("Fechar janela"));
            DockPanel.SetDock(x, System.Windows.Controls.Dock.Right); head.Children.Add(x);
            TextBlock t = Ui.Text(w.Title, 12, false); t.TextTrimming = TextTrimming.CharacterEllipsis; head.Children.Add(t);
            d.Children.Add(new Image { Source = it.Img.Source, Width = 56, Height = 56, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            b.MouseEnter += delegate { b.Background = Ui.Brush("#2EFFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            x.MouseEnter += delegate { x.Background = Ui.Brush("#E0443E"); }; x.MouseLeave += delegate { x.Background = Brushes.Transparent; };
            x.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; N.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); Close2(); };
            b.MouseLeftButtonUp += delegate { Close2(); WinList.Activate(w.H); };
            return b;
        }
        public void Close2() { if (For == null) return; For = null; Drop2(); Hide(); }
        // Inclui o caminho entre o icone e a janela, para o mouse poder subir sem ela sumir.
        public bool Contains(POINT p, int reach)
        {
            RECT r; if (hwnd == IntPtr.Zero || !N.GetWindowRect(hwnd, out r)) return false;
            return p.X >= r.L - 6 && p.X <= r.R + 6 && p.Y >= r.T - 6 && p.Y <= r.B + reach;
        }
    }

    // ================================================================== Barra superior
    public class TopBar : Window
    {
        public readonly DockPanel Root = new DockPanel { Background = Ui.Brush("#01000000"), LastChildFill = false };
        const double HeightDip = 28;
        readonly TextBlock app = Ui.Text(L.T("Área de trabalho"), 13, true), clock = Ui.Text("", 13, false), stats = Ui.Text("", 12, false);
        readonly TextBlock net = Ui.Glyph("\uE701", 14), bat = Ui.Glyph("\uE83F", 16), batText = Ui.Text("", 12, false), tray = Ui.Glyph("\uE70D", 10);
        readonly Border batBox, statBox; readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        readonly List<KeyValuePair<Border, string>> tips = new List<KeyValuePair<Border, string>>();
        IntPtr hwnd, target; double dpi = 1.25; uint callback, taskbarCreated; bool registered, hiddenForGame; int n; long i0, k0, u0;

        public TopBar()
        {
            Title = "MyDockGlass barra"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ShowActivated = false; Topmost = true; Height = HeightDip; Content = Root; FontFamily = Ui.Font;

            Border logo = Btn(Ui.Glyph("\uE977", 14), "Menu do sistema", delegate { Flyout.Toggle<SystemPanel>(); });
            Border name = Btn(app, "Menu do app ativo", null); name.MouseLeftButtonUp += delegate { Popup2(AppMenu(), name); };
            Left2(logo, 6); Left2(name, 0);

            Right2(Btn(clock, "Calendário", delegate { Flyout.Toggle<CalendarPanel>(); }), 6);
            Right2(Btn(Ui.Glyph("\uE9E9", 14), "Controles", delegate { Flyout.Toggle<ControlPanel>(); }), 0);
            Right2(Btn(Ui.Glyph("\uE721", 13), "Buscar apps", delegate { Program.Pad.Toggle(); }), 0);
            Right2(Btn(net, "Rede e Bluetooth", delegate { Flyout.Toggle<ControlPanel>(); }), 0);
            StackPanel bp = new StackPanel { Orientation = Orientation.Horizontal }; batText.Margin = new Thickness(0, 0, 5, 0); bp.Children.Add(batText); bp.Children.Add(bat);
            batBox = Btn(bp, "Bateria", delegate { Shell.Launch2("ms-settings:batterysaver"); }); Right2(batBox, 0);
            Right2(Btn(tray, "Mostrar ou esconder a barra do Windows", delegate { Cfg.Set("hidetaskbar", !Cfg.On("hidetaskbar", false)); Taskbar.Apply(); }), 0);
            stats.Foreground = Ui.Brush("#C8FFFFFF"); statBox = Btn(stats, "Abrir o Gerenciador de Tarefas", delegate { Shell.Launch2("taskmgr.exe"); }); Right2(statBox, 0);

            Root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.OriginalSource == Root && Flyout.Current != null) Flyout.Current.Leave(null); };
            Relabel();

            SourceInitialized += delegate
            {
                hwnd = new WindowInteropHelper(this).Handle; N.MakeOverlay(this, true); N.Blur(hwnd, true, 0x8C2A2422);
                dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
                callback = N.RegisterWindowMessage("MyDockGlass.AppBar"); taskbarCreated = N.RegisterWindowMessage("TaskbarCreated");
                HwndSource.FromHwnd(hwnd).AddHook(Hook); Register();
                timer.Interval = TimeSpan.FromMilliseconds(400); timer.Tick += delegate { try { Tick(); } catch (Exception ex) { Program.Log(ex); } }; timer.Start(); Tick();
            };
            Closed += delegate { timer.Stop(); Unregister(); };
        }
        public void Relabel()
        {
            L.Tag(this); foreach (KeyValuePair<Border, string> t in tips) { t.Key.ToolTip = L.T(t.Value); System.Windows.Automation.AutomationProperties.SetName(t.Key, L.T(t.Value)); }
            if (IsLoaded) Tick();
        }
        public string[] Tips { get { return tips.Select(t => t.Value).ToArray(); } }
        // Usado pela demonstracao: centro de um botao na tela, em pixels.
        public POINT CenterOf(string tip) { Border b = tips.First(x => x.Value == tip).Key; Point c = b.PointToScreen(new Point(b.ActualWidth / 2, b.ActualHeight / 2)); POINT p = new POINT(); p.X = (int)c.X; p.Y = (int)c.Y; return p; }
        Border Btn(FrameworkElement c, string tip, Action act)
        {
            c.HorizontalAlignment = HorizontalAlignment.Center;
            Border b = new Border { Child = c, Padding = new Thickness(9, 0, 9, 1), Margin = new Thickness(0, 2, 0, 2), CornerRadius = new CornerRadius(5), Background = Brushes.Transparent };
            tips.Add(new KeyValuePair<Border, string>(b, tip));
            b.MouseEnter += delegate { b.Background = Ui.Brush("#33FFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            if (act != null) b.MouseLeftButtonUp += delegate { act(); };
            return b;
        }
        void Left2(Border b, double m) { b.Margin = new Thickness(m, 2, 0, 2); DockPanel.SetDock(b, System.Windows.Controls.Dock.Left); Root.Children.Add(b); }
        void Right2(Border b, double m) { b.Margin = new Thickness(0, 2, m, 2); DockPanel.SetDock(b, System.Windows.Controls.Dock.Right); Root.Children.Add(b); }

        // ---- reserva o espaco no topo, para janelas maximizadas nao ficarem por baixo
        APPBARDATA Data() { APPBARDATA d = new APPBARDATA(); d.cb = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = hwnd; d.msg = callback; d.edge = 1; return d; }
        void Register()
        {
            APPBARDATA d = Data(); if (!registered) { N.SHAppBarMessage(0, ref d); registered = true; }
            Dock2();
        }
        void Dock2()
        {
            RECT m = N.Primary().Mon; APPBARDATA d = Data(); int h = (int)Math.Round(HeightDip * dpi);
            d.rc = m; d.rc.B = m.T + h; N.SHAppBarMessage(2, ref d); d.rc.B = d.rc.T + h; N.SHAppBarMessage(3, ref d);
            Left = d.rc.L / dpi; Top = d.rc.T / dpi; Width = d.rc.W / dpi;
            N.SetWindowPos(hwnd, N.TOPMOST, d.rc.L, d.rc.T, d.rc.W, h, 0x10);
        }
        public void Unregister() { if (!registered) return; registered = false; APPBARDATA d = Data(); N.SHAppBarMessage(1, ref d); }
        IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if ((uint)msg == callback && w.ToInt32() == 1 && registered) Dispatcher.BeginInvoke(new Action(Dock2));
            else if ((uint)msg == taskbarCreated && registered) { registered = false; Dispatcher.BeginInvoke(new Action(Register)); }
            return IntPtr.Zero;
        }

        // ---- conteudo
        public void Tick()
        {
            clock.Text = L.ShortDate(DateTime.Now) + "  " + L.Time(DateTime.Now);
            IntPtr f = N.GetForegroundWindow();
            bool fs = N.IsFullscreen(f);
            if (fs != hiddenForGame && hwnd != IntPtr.Zero) { hiddenForGame = fs; N.ShowWindow(hwnd, fs ? 0 : 4); if (!fs) N.SetWindowPos(hwnd, N.TOPMOST, 0, 0, 0, 0, 0x13); }
            if (N.IsDesktop(f)) { target = IntPtr.Zero; app.Text = L.T("Área de trabalho"); }
            else if (!WinList.IsOurs(f) && f != target) { target = f; app.Text = NameOf(f); }
            if (n++ % 5 != 0) return;

            System.Windows.Forms.PowerStatus ps = System.Windows.Forms.SystemInformation.PowerStatus;
            bool has = (ps.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1;
            batBox.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            if (has)
            {
                int l = (int)Math.Round(ps.BatteryLifePercent * 10); bool on = ps.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
                batText.Text = Math.Round(ps.BatteryLifePercent * 100) + "%";
                bat.Text = on ? (l >= 10 ? "\uEA93" : l == 9 ? "\uE83E" : ((char)(0xE85A + l)).ToString()) : (l >= 10 ? "\uE83F" : ((char)(0xE850 + l)).ToString());
            }
            NetworkInterface[] up = NetworkInterface.GetAllNetworkInterfaces().Where(i => i.OperationalStatus == OperationalStatus.Up && i.GetIPProperties().GatewayAddresses.Count > 0).ToArray();
            net.Text = up.Length == 0 ? "\uEB55" : up.Any(i => i.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ? "\uE701" : "\uE839";
            tray.Text = Cfg.On("hidetaskbar", false) ? "\uE70E" : "\uE70D";
            statBox.Visibility = Cfg.On("stats", true) ? Visibility.Visible : Visibility.Collapsed;
            long a, b, c; N.GetSystemTimes(out a, out b, out c); double tot = (b - k0) + (c - u0), cpu = tot > 0 && k0 > 0 ? 100 * (1 - (a - i0) / tot) : 0; i0 = a; k0 = b; u0 = c;
            MEMSTATUS ms = new MEMSTATUS(); N.GlobalMemoryStatusEx(ms);
            stats.Text = string.Format("CPU {0:0}%   RAM {1}%", Math.Max(0, cpu), ms.Load);
        }
        string NameOf(IntPtr h)
        {
            WinInfo w = WinList.Describe(h, ""); string key = w.Aumid + "|" + w.Exe, s;
            if (names.TryGetValue(key, out s)) return s;
            string id = w.Aumid.Length > 0 && Shell.InAppsFolder(w.Aumid) ? w.Aumid : w.ProcAumid.Length > 0 && Shell.InAppsFolder(w.ProcAumid) ? w.ProcAumid : w.Exe;
            s = id.Length > 0 ? Shell.NameOf(id) : N.TitleOf(h);
            return names[key] = s;
        }

        // ---- menus
        void Popup2(ContextMenu m, FrameworkElement at) { Program.Dock.ShowMenu(m, at, 0, at.ActualHeight + 4, PlacementMode.Bottom); }
        ContextMenu AppMenu()
        {
            ContextMenu m = Ui.Menu(); IntPtr h = target; bool ok = h != IntPtr.Zero && N.IsWindow(h);
            Ui.Item(m, L.T("Minimizar"), delegate { N.ShowWindowAsync(h, 6); }).IsEnabled = ok;
            Ui.Item(m, ok && N.IsZoomed(h) ? L.T("Restaurar tamanho") : L.T("Maximizar"), delegate { N.ShowWindowAsync(h, N.IsZoomed(h) ? 9 : 3); }).IsEnabled = ok;
            Ui.Sep(m);
            Ui.Item(m, L.T("Fechar janela"), delegate { N.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }).IsEnabled = ok;
            Ui.Icon((MenuItem)m.Items[0], "\uE921"); Ui.Icon((MenuItem)m.Items[1], ok && N.IsZoomed(h) ? "\uE923" : "\uE922"); Ui.Icon((MenuItem)m.Items[3], "\uE8BB");
            return m;
        }
    }

    // ================================================================== Imagens de teste (MyDockGlass.exe --render pasta)
    public static class SelfTest
    {
        public static void Run(string dir)
        {
            Directory.CreateDirectory(dir);
            DockWindow d = new DockWindow(); d.Content = null; d.Pose(.42, true); Shot(d.Root, 1536, 230, System.IO.Path.Combine(dir, "dock.png"));
            TopBar b = new TopBar(); b.Tick(); b.Content = null; Shot(b.Root, 1536, 28, System.IO.Path.Combine(dir, "barra.png"));
            AppGrid l = new AppGrid(false); l.LoadNow(); l.Content = null; File.WriteAllLines(System.IO.Path.Combine(dir, "apps.txt"), l.Apps.Select(x => (l.Visible(x) ? "mostra  " : "oculta  ") + x.Name + "  |  " + (x.Target.Length > 0 ? x.Target : x.Id)).ToArray()); Shot(l.Root, 1536, 864, System.IO.Path.Combine(dir, "grade.png"));
            SettingsWindow w = new SettingsWindow(); w.Content = null; for (int i = 0; i < 5; i++) { w.Go(i); Panel o = w.Root.Parent as Panel; if (o != null) o.Children.Clear(); Shot(w.Root, 760, 540, System.IO.Path.Combine(dir, "ajustes" + i + ".png")); }
        }
        // Percorre as funcoes com um cursor simulado, sem tocar no mouse. Nao salva nada na configuracao.
        public static void Demo(string dir)
        {
            Directory.CreateDirectory(dir); string calc = "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"; List<string> log = new List<string>();
            Cfg.Set("hide", "never"); DockWindow d = Program.Dock; Queue<Action> q = new Queue<Action>();
            Func<DockItem> it = delegate { return d.Find(calc); };
            Func<string> state = delegate { DockItem c = it(); if (c == null || c.Windows.Count == 0) return "sem janela"; IntPtr h = c.Windows[0].H; return N.IsIconic(h) ? "minimizada" : N.GetForegroundWindow() == h ? "na frente" : "aberta"; };
            q.Enqueue(delegate { N.Fake = new POINT(); Shell.Launch(calc); });
            q.Enqueue(delegate { }); q.Enqueue(delegate { });
            q.Enqueue(delegate { log.Add("calculadora apareceu no Dock: " + (it() != null) + ", " + state()); Grab(dir, "1-dock"); if (it() != null) N.Fake = d.CenterOf(it()); });
            q.Enqueue(delegate { });
            q.Enqueue(delegate { Grab(dir, "2-previa"); POINT c = d.CenterOf(it()), v = c; v.X = 60; log.Add("Windows entrega o clique no icone: " + d.Receives(c) + "; area vazia ao lado passa direto: " + !d.Receives(v)); if (it() != null) d.DemoClick(it()); });
            q.Enqueue(delegate { log.Add("clique 1: " + state()); if (it() != null) d.DemoClick(it()); });
            q.Enqueue(delegate { log.Add("clique 2: " + state()); if (it() != null) d.DemoClick(it()); });
            q.Enqueue(delegate { log.Add("clique 3: " + state()); N.Fake = new POINT(); foreach (WinInfo w in it() == null ? new List<WinInfo>() : it().Windows) N.PostMessage(w.H, 0x10, IntPtr.Zero, IntPtr.Zero); d.DemoMenu(); });
            q.Enqueue(delegate { Grab(dir, "3-menu"); d.Demo.IsOpen = false; });
            q.Enqueue(delegate { log.Add("calculadora saiu do Dock: " + (it() == null || it().Leaving)); Program.Pad.Toggle(); });
            q.Enqueue(delegate { Grab(dir, "4-grade"); Program.Pad.Dismiss(); Cfg.Set("hidetaskbar", true); Taskbar.Apply(); });
            q.Enqueue(delegate { }); q.Enqueue(delegate { });
            q.Enqueue(delegate { MONITORINFO m = N.Primary(); log.Add("barra do Windows escondida: " + !N.IsWindowVisible(N.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null)) + ", area util ate " + m.Work.B + " de " + m.Mon.B); Grab(dir, "5-sem-barra"); Cfg.Set("hidetaskbar", false); Taskbar.Apply(); });
            q.Enqueue(delegate { log.Add("barra do Windows voltou: " + N.IsWindowVisible(N.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null)) + ", area util ate " + N.Primary().Work.B); });
            q.Enqueue(delegate { File.WriteAllLines(System.IO.Path.Combine(dir, "demo.txt"), log.ToArray()); Program.Quit(); });
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
            t.Tick += delegate { if (q.Count == 0) { t.Stop(); return; } try { q.Dequeue()(); } catch (Exception ex) { log.Add("ERRO " + ex); } }; t.Start();
        }
        static void Play(Queue<Action> q, List<string> log, Func<bool> ready)
        {
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) }; bool go = false;
            t.Tick += delegate { if (!go && !(go = ready())) return; if (q.Count == 0) { t.Stop(); return; } try { q.Dequeue()(); } catch (Exception ex) { log.Add("ERRO " + ex); } }; t.Start();
        }
        // Cria, renomeia e altera uma pasta da grade de apps com gestos simulados.
        public static void DemoFolders(string dir)
        {
            Directory.CreateDirectory(dir); List<string> log = new List<string>(); Queue<Action> q = new Queue<Action>(); AppGrid p = Program.Pad; string a = "Calculadora", b = "Bloco de notas", c = "Câmera"; Point free = new Point(768, 20);
            q.Enqueue(delegate { p.IsHitTestVisible = Program.Dock.IsHitTestVisible = false; p.Toggle(); }); // o mouse de verdade nao interfere no teste
            q.Enqueue(delegate { p.DemoDrag(a, p.Spot(b)); });
            q.Enqueue(delegate { Grab(dir, "p1-arrastando"); p.Release(p.Spot(b)); log.Add("criada: " + p.Summary); });
            q.Enqueue(delegate { Grab(dir, "p2-nomeando"); p.DemoName("Escritório"); });
            q.Enqueue(delegate { Point s = p.Spot("Escritório"); p.DemoDrag(c, s); p.Release(s); log.Add("nome e terceiro app: " + p.Summary); });
            q.Enqueue(delegate { Grab(dir, "p3-grade"); p.DemoOpen("Escritório"); });
            q.Enqueue(delegate { Grab(dir, "p4-aberta"); p.DemoDrag(a, free); });
            q.Enqueue(delegate { p.Release(free); log.Add("calculadora tirada: " + p.Summary); log.Add("gravado como: " + string.Join(" ; ", Cfg.Folders.ToArray())); });
            q.Enqueue(delegate { log.Add("continua aberto: " + p.Opened); p.Dismiss(); });
            q.Enqueue(delegate { File.WriteAllLines(System.IO.Path.Combine(dir, "pastas.txt"), log.ToArray()); Program.Quit(); });
            Play(q, log, delegate { return p.Apps.Count > 0; });
        }
        // Abre os paineis de calendario e de controles. O volume muda 2% por um instante e volta.
        public static void DemoPanels(string dir)
        {
            Directory.CreateDirectory(dir); List<string> log = new List<string>(); Queue<Action> q = new Queue<Action>(); Flyout old = null;
            q.Enqueue(delegate { Flyout.Toggle<CalendarPanel>(); });
            q.Enqueue(delegate { Grab(dir, "c1-calendario"); CalendarPanel c = (CalendarPanel)Flyout.Current; string a = c.Label; c.Move(1); log.Add("mes: " + a + " -> " + c.Label); });
            q.Enqueue(delegate { Grab(dir, "c2-proximo-mes"); old = Flyout.Current; Flyout.Toggle<ControlPanel>(); });
            q.Enqueue(delegate { }); q.Enqueue(delegate { });
            q.Enqueue(async delegate { Grab(dir, "c3-controles"); log.Add("trocou de painel: " + (!old.IsVisible && Flyout.Current is ControlPanel)); string s = await ((ControlPanel)Flyout.Current).Check(); log.Add(s); });
            q.Enqueue(delegate { }); q.Enqueue(delegate { old = Flyout.Current; Flyout.Toggle<ControlPanel>(); });
            q.Enqueue(delegate { log.Add("segundo clique fecha: " + (Flyout.Current == null && !old.IsVisible)); File.WriteAllLines(System.IO.Path.Combine(dir, "paineis.txt"), log.ToArray()); Program.Quit(); });
            Play(q, log, delegate { return Program.Bar != null; });
        }
        static IEnumerable<TextBlock> Texts(DependencyObject o)
        {
            TextBlock t = o as TextBlock; if (t != null) yield return t;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) foreach (TextBlock x in Texts(VisualTreeHelper.GetChild(o, i))) yield return x;
        }
        // Procura texto cortado ou que ficou em portugues.
        static void Inspect(FrameworkElement e, string where, List<string> log)
        {
            foreach (TextBlock t in Texts(e).Where(x => x.Text.Length > 0 && x.IsVisible | x.ActualWidth > 0))
            {
                if (L.T(t.Text) != t.Text) log.Add(where + ": NAO TRADUZIDO " + t.Text);
                TextBlock free = new TextBlock { Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, FontWeight = t.FontWeight, Language = t.Language }; free.Measure(new Size(9999, 9999));
                if (t.TextWrapping == TextWrapping.NoWrap && free.DesiredSize.Width > t.ActualWidth + 1) log.Add(where + ": CORTADO " + t.Text + " (" + free.DesiredSize.Width.ToString("0") + " em " + t.ActualWidth.ToString("0") + ")");
            }
        }
        // Troca o idioma pela janela de ajustes e depois desenha todas as telas em todos os idiomas.
        public static void DemoLangs(string dir)
        {
            Directory.CreateDirectory(dir); List<string> log = new List<string>(); Queue<Action> q = new Queue<Action>(); SettingsWindow w = null;
            q.Enqueue(delegate { log.Add("automatico: " + L.Name + "; dicas sem traducao: " + Program.Bar.Tips.Count(t => !L.Has(t))); w = SettingsWindow.Open(); w.Go(4); });
            q.Enqueue(delegate { w.Find<Button>(0).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); });
            q.Enqueue(delegate { Grab(dir, "i1-menu"); ((MenuItem)w.LangMenu.Items[3]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); w.LangMenu.IsOpen = false; });
            q.Enqueue(delegate { Grab(dir, "i2-ingles"); log.Add("trocou ao vivo: " + L.Name + ", " + w.Title + ", " + Program.Dock.Find("@pad").Name + ", gravado " + Cfg.Get("lang", "?")); w.Close(); Program.Pad.Toggle(); });
            q.Enqueue(delegate { Grab(dir, "i3-grade"); Program.Pad.Dismiss(); });
            foreach (string code in L.Codes)
            {
                string c = code; q.Enqueue(delegate
                {
                    Cfg.Set("lang", c); Program.Relabel(); SettingsWindow s = new SettingsWindow(); s.Content = null;
                    for (int i = 0; i < 5; i++) { s.Go(i); Panel o = s.Root.Parent as Panel; if (o != null) o.Children.Clear(); Shot(s.Root, 760, i == 0 ? 540 : 560, System.IO.Path.Combine(dir, c + "-" + i + ".png")); Inspect(s.Root, c + " ajustes " + i, log); }
                    foreach (Ask a in new[] { Ask.Power(false), Ask.Power(true) }) { FrameworkElement e = a.Take(); string n = c + "-" + a.Title.Length + "-pergunta"; Shot(e, 420, 330, System.IO.Path.Combine(dir, n + ".png")); Inspect(e, n, log); a.Close(); }
                    foreach (Flyout f in new Flyout[] { new CalendarPanel(), new ControlPanel(), new SystemPanel() }) { string n = f.GetType().Name; FrameworkElement e = f.Take(); Shot(e, 358, f is ControlPanel ? 290 : 440,System.IO.Path.Combine(dir, c + "-" + n + ".png")); Inspect(e, c + " " + n, log); f.Close(); }
                    Inspect(Program.Bar.Root, c + " barra", log); log.Add(c + " ok");
                });
            }
            q.Enqueue(delegate { File.WriteAllLines(System.IO.Path.Combine(dir, "idiomas.txt"), log.ToArray()); Program.Quit(); });
            Play(q, log, delegate { return Program.Pad.Apps.Count > 0; });
        }
        // Clica de verdade no mesmo botao duas vezes: a segunda precisa fechar. Move o mouse por alguns segundos e devolve.
        [DllImport("user32")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32")] static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
        static void RealClick(POINT p) { SetCursorPos(p.X, p.Y); mouse_event(2, 0, 0, 0, IntPtr.Zero); mouse_event(4, 0, 0, 0, IntPtr.Zero); }
        public static void DemoClicks(string dir)
        {
            Directory.CreateDirectory(dir); List<string> log = new List<string>(); Queue<Action> q = new Queue<Action>(); DockWindow d = Program.Dock; POINT home; N.GetCursorPos(out home); Cfg.Set("hide", "never");
            q.Enqueue(delegate { });
            // Menu do sistema e pergunta de desligar. No modo de teste o comando so e anotado, nunca executado.
            Func<FrameworkElement, POINT> mid = delegate(FrameworkElement e) { Point c = e.PointToScreen(new Point(e.ActualWidth / 2, e.ActualHeight / 2)); POINT p = new POINT(); p.X = (int)c.X; p.Y = (int)c.Y; return p; };
            Action menu = delegate { RealClick(Program.Bar.CenterOf("Menu do sistema")); }, off = delegate { RealClick(mid(((SystemPanel)Flyout.Current).Off)); };
            q.Enqueue(menu); q.Enqueue(delegate { Grab(dir, "m1-menu"); off(); });
            q.Enqueue(delegate { Grab(dir, "m2-pergunta"); log.Add("pergunta aberta: " + (Ask.Current != null) + "; menu fechou: " + (Flyout.Current == null) + "; foco no cancelar: " + Ask.Current.No.IsKeyboardFocused); RealClick(mid(Ask.Current.No)); });
            q.Enqueue(delegate { log.Add("cancelar fecha: " + (Ask.Current == null) + "; nada executado: " + (Ask.Tested == null)); menu(); }); q.Enqueue(off);
            q.Enqueue(delegate { POINT p = new POINT(); p.X = 300; p.Y = 500; if (Ask.Current != null) RealClick(p); }); q.Enqueue(delegate { log.Add("clicar fora cancela: " + (Ask.Current == null && Ask.Tested == null)); menu(); }); q.Enqueue(off);
            q.Enqueue(delegate { if (Ask.Current != null && Ask.Current.IsActive) N.Keys(0x1B); else log.Add("SEM FOCO"); }); q.Enqueue(delegate { log.Add("Esc cancela: " + (Ask.Current == null && Ask.Tested == null)); menu(); }); q.Enqueue(off);
            q.Enqueue(delegate { if (Ask.Current != null && Ask.Current.IsActive) N.Keys(0x0D); else log.Add("SEM FOCO"); }); q.Enqueue(delegate { log.Add("Enter cai no cancelar: " + (Ask.Current == null && Ask.Tested == null)); menu(); }); q.Enqueue(off);
            q.Enqueue(delegate { if (Cfg.ReadOnly) RealClick(mid(Ask.Current.Yes)); }); q.Enqueue(delegate { log.Add("confirmar desligar mandaria: " + Ask.Tested); Ask.Tested = null; menu(); });
            q.Enqueue(delegate { RealClick(mid(((SystemPanel)Flyout.Current).Restart)); }); q.Enqueue(delegate { Grab(dir, "m3-reiniciar"); if (Cfg.ReadOnly) RealClick(mid(Ask.Current.Yes)); }); q.Enqueue(delegate { log.Add("confirmar reiniciar mandaria: " + Ask.Tested); });
            foreach (string b in new[] { "grade", "Calendário", "Controles", "Menu do sistema" })
            {
                string n = b; Action click = delegate { RealClick(n == "grade" ? d.CenterOf(d.Find("@pad")) : Program.Bar.CenterOf(n)); }; Func<bool> open = delegate { return n == "grade" ? Program.Pad.Opened : Flyout.Current != null; };
                q.Enqueue(click); q.Enqueue(delegate { log.Add(n + ": clique 1 abre: " + open()); click(); }); q.Enqueue(delegate { log.Add(n + ": clique 2 fecha: " + !open()); click(); });
                q.Enqueue(delegate { log.Add(n + ": clique 3 abre: " + open()); click(); }); q.Enqueue(delegate { log.Add(n + ": clique 4 fecha: " + !open()); Program.Pad.Dismiss(); if (Flyout.Current != null) Flyout.Current.Leave(null); }); q.Enqueue(delegate { });
            }
            q.Enqueue(delegate { SetCursorPos(home.X, home.Y); File.WriteAllLines(System.IO.Path.Combine(dir, "cliques.txt"), log.ToArray()); Program.Quit(); });
            Play(q, log, delegate { return Program.Pad.Apps.Count > 0; });
        }
        // Liga a opcao de inicio pela propria janela de ajustes. So roda com MYDOCKGLASS_RAIZ definido.
        public static void DemoStart()
        {
            Queue<Action> q = new Queue<Action>(); SettingsWindow w = null;
            q.Enqueue(delegate { w = SettingsWindow.Open(); w.Go(4); });
            q.Enqueue(delegate { w.Find<CheckBox>(0).IsChecked = true; });
            Play(q, new List<string>(), delegate { return true; });
        }

        // Mede a suavidade da grade de apps e aciona os controles dos ajustes. Tambem nao salva nada.
        public static void DemoSettings(string dir)
        {
            Directory.CreateDirectory(dir); List<string> log = new List<string>(); Queue<Action> q = new Queue<Action>(); DockWindow d = Program.Dock; SettingsWindow w = null;
            bool sampling = true; List<KeyValuePair<long, double>> light = new List<KeyValuePair<long, double>>(); Stopwatch sw = Stopwatch.StartNew(); long t0 = 0, t1 = 0;
            Thread eye = new Thread(delegate()
            {
                using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(24, 24)) using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b))
                    while (sampling)
                    {
                        g.CopyFromScreen(60, 560, 0, 0, b.Size); double sum = 0; for (int i = 0; i < 24; i += 4) for (int j = 0; j < 24; j += 4) sum += b.GetPixel(i, j).GetBrightness() * 255;
                        light.Add(new KeyValuePair<long, double>(sw.ElapsedMilliseconds, sum / 36)); Thread.Sleep(4);
                    }
            });
            Func<long, long, string> curve = delegate(long a, long b) { return string.Join(" ", light.Where(x => x.Key >= a && x.Key <= b).Select(x => x.Value.ToString("0")).ToArray()); };
            Action<string> frames = delegate(string n) { List<double> f = Program.Pad.Frames; if (f.Count > 0) log.Add(n + ": " + f.Count + " quadros, media " + f.Average().ToString("0.0") + " ms, pior " + f.Max().ToString("0.0") + " ms"); f.Clear(); };
            q.Enqueue(delegate { Program.Pad.Frames.Clear(); Program.Pad.Toggle(); });
            q.Enqueue(delegate { frames("abrir"); Program.Pad.Dismiss(); });
            q.Enqueue(delegate { frames("fechar"); Program.Pad.Toggle(); });
            q.Enqueue(delegate { frames("abrir de novo"); Grab(dir, "grade-real"); Program.Pad.Dismiss(); });
            q.Enqueue(delegate { eye.Start(); Program.Pad.Frames.Clear(); });
            q.Enqueue(delegate { t0 = sw.ElapsedMilliseconds; Program.Pad.Toggle(); });
            q.Enqueue(delegate { frames("abrir com sensor"); t1 = sw.ElapsedMilliseconds; Program.Pad.Dismiss(); });
            q.Enqueue(delegate { frames("fechar com sensor"); sampling = false; eye.Join(); log.Add("brilho abrindo: " + curve(t0, t0 + 550)); log.Add("brilho fechando: " + curve(t1, t1 + 450)); });
            q.Enqueue(delegate { w = SettingsWindow.Open(); });
            q.Enqueue(delegate { w.Find<System.Windows.Controls.Slider>(0).Value = 72; });
            q.Enqueue(delegate { Grab(dir, "ajustes-ao-vivo"); log.Add("tamanho aplicado: " + Cfg.Get("size", "?")); w.Find<CheckBox>(0).IsChecked = false; log.Add("previas: " + Cfg.Get("previews", "?")); w.Go(1); });
            q.Enqueue(delegate { string a = string.Join(", ", d.Pins.Take(3).Select(p => p.Name).ToArray()); w.Find<Button>(1).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); log.Add("ordem: " + a + "  ->  " + string.Join(", ", d.Pins.Take(3).Select(p => p.Name).ToArray())); w.Go(3); });
            q.Enqueue(delegate { w.Find<CheckBox>(0).IsChecked = false; log.Add("barra superior desligada: " + (Program.Bar == null)); w.Find<CheckBox>(0).IsChecked = true; log.Add("ligada de novo: " + (Program.Bar != null)); w.Close(); });
            q.Enqueue(delegate { File.WriteAllLines(System.IO.Path.Combine(dir, "demo.txt"), log.ToArray()); Program.Quit(); });
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            DispatcherTimer wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) }; wait.Tick += delegate { wait.Stop(); t.Start(); }; wait.Start(); // espera os icones carregarem
            t.Tick += delegate { if (q.Count == 0) { t.Stop(); return; } try { q.Dequeue()(); } catch (Exception ex) { log.Add("ERRO " + ex); } };
        }
        static void Grab(string dir, string name)
        {
            RECT m = N.Primary().Mon;
            using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(m.W, m.H)) using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b))
            { g.CopyFromScreen(m.L, m.T, 0, 0, b.Size); b.Save(System.IO.Path.Combine(dir, name + ".png")); }
        }
        static void Shot(FrameworkElement e, double w, double h, string file)
        {
            Grid g = new Grid { Width = w, Height = h, Background = new LinearGradientBrush(Color.FromRgb(40, 70, 130), Color.FromRgb(150, 80, 120), 0) }; g.Children.Add(e);
            g.Measure(new Size(w, h)); g.Arrange(new Rect(0, 0, w, h)); g.UpdateLayout();
            RenderTargetBitmap r = new RenderTargetBitmap((int)(w * 1.25), (int)(h * 1.25), 120, 120, PixelFormats.Pbgra32); r.Render(g);
            PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (FileStream f = File.Create(file)) p.Save(f);
        }
    }
}
